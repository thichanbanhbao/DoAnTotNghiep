using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace JobMarket.Web.Controllers
{
    [Authorize]
    public class FileUploadController : Controller
    {
        private readonly IWebHostEnvironment _env;

        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp"
        };

        private static readonly HashSet<string> AllowedFileExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp",
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
            ".txt", ".csv", ".zip", ".rar", ".7z", ".mp3", ".mp4"
        };

        public FileUploadController(IWebHostEnvironment env)
        {
            _env = env;
        }

        [HttpPost]
        public async Task<IActionResult> UploadImage(IFormFile? upload, string? CKEditorFuncNum, string? CKEditor, string? langCode, string? type)
        {
            var file = upload ?? Request.Form.Files.FirstOrDefault();
            if (file == null || file.Length == 0)
            {
                return Content("Không có tệp nào được tải lên.");
            }

            var kind = string.Equals(type, "Files", StringComparison.OrdinalIgnoreCase)
                ? JobMarket.Web.Services.UploadKind.ImageOrDocument
                : JobMarket.Web.Services.UploadKind.Image;
            var validationError = JobMarket.Web.Services.UploadSecurity.Validate(file, kind);
            if (validationError != null)
            {
                if (!string.IsNullOrEmpty(CKEditorFuncNum))
                {
                    var errScript = $"<script type=\"text/javascript\">window.parent.CKEDITOR.tools.callFunction({SanitizeJs(CKEditorFuncNum)}, \"\", \"{SanitizeJs(validationError)}\");</script>";
                    return Content(errScript, "text/html; charset=utf-8");
                }
                return BadRequest(new { success = false, message = validationError });
            }
            var ext = Path.GetExtension(file.FileName);

            var subFolder = string.Equals(type, "Files", StringComparison.OrdinalIgnoreCase) ? "files" : "blog";
            var directoryPath = Path.Combine(_env.WebRootPath, "uploads", subFolder);
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            var safeBaseName = SanitizeFileName(Path.GetFileNameWithoutExtension(file.FileName));
            var fileName = $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid().ToString("N")[..6]}_{safeBaseName}{ext.ToLowerInvariant()}";
            var filePath = Path.Combine(directoryPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var url = $"/uploads/{subFolder}/{fileName}";

            if (!string.IsNullOrEmpty(CKEditorFuncNum))
            {
                string response = $"<script type=\"text/javascript\">window.parent.CKEDITOR.tools.callFunction({SanitizeJs(CKEditorFuncNum)}, \"{url}\", \"\");</script>";
                return Content(response, "text/html; charset=utf-8");
            }

            return Json(new
            {
                uploaded = 1,
                fileName = fileName,
                url = url,
                success = true
            });
        }

        private bool TryResolveMediaScope(string? requestedFolder, string resourceType,
            out string basePhysicalDir, out string baseUrl, out string normalizedFolder,
            out string currentPhysicalDir, out HashSet<string> allowedSet, out bool isAdmin, out string scopeLabel)
        {
            var (_, _, _, resAllowedSet) = GetResourceTypeConfig(resourceType);
            allowedSet = resAllowedSet;
            isAdmin = User?.IsInRole("Admin") == true || User?.IsInRole("Content") == true;
            normalizedFolder = NormalizeFolderPath(requestedFolder);

            if (isAdmin)
            {
                EnsureStandardUploadFolders();
                basePhysicalDir = Path.Combine(_env.WebRootPath, "uploads");
                baseUrl = "/uploads";
                currentPhysicalDir = ResolveSafeSubPath(basePhysicalDir, normalizedFolder);
                if (!Directory.Exists(currentPhysicalDir))
                {
                    Directory.CreateDirectory(currentPhysicalDir);
                }
                scopeLabel = "Toàn hệ thống (Admin)";
                return true;
            }

            string rawUserId = User?.FindFirstValue("UserID")
                ?? User?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User?.Identity?.Name
                ?? string.Empty;
            string safeUserId = SanitizeFolderName(rawUserId);
            if (string.IsNullOrWhiteSpace(safeUserId))
            {
                basePhysicalDir = "";
                baseUrl = "";
                currentPhysicalDir = "";
                scopeLabel = "";
                return false;
            }

            basePhysicalDir = Path.Combine(_env.WebRootPath, "uploads", "users", safeUserId);
            baseUrl = $"/uploads/users/{safeUserId}";

            string[] userSubFolders = User?.IsInRole("Employer") == true
                ? new[] { "companies", "avatars", "files" }
                : new[] { "avatars", "cvs", "certificates", "files" };

            foreach (var sub in userSubFolders)
            {
                string subPath = Path.Combine(basePhysicalDir, sub);
                if (!Directory.Exists(subPath))
                {
                    Directory.CreateDirectory(subPath);
                }
            }

            // Chặn non-admin truy cập thư mục hệ thống của Admin
            string topSegment = normalizedFolder.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            if (string.Equals(topSegment, "blog", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(topSegment, "banners", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(topSegment, "partners", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(topSegment, "users", StringComparison.OrdinalIgnoreCase))
            {
                normalizedFolder = "/";
            }

            currentPhysicalDir = ResolveSafeSubPath(basePhysicalDir, normalizedFolder);
            if (!Directory.Exists(currentPhysicalDir))
            {
                Directory.CreateDirectory(currentPhysicalDir);
            }
            scopeLabel = "Thư viện cá nhân";
            return true;
        }

        [HttpGet]
        public IActionResult MediaList(string? folder = "/", string? type = "Images", string? q = null)
        {
            string resourceType = NormalizeResourceType(type);
            if (!TryResolveMediaScope(folder, resourceType, out string basePhysicalDir, out string baseUrl,
                out string normalizedFolder, out string currentPhysicalDir, out var allowedSet, out bool isAdmin, out string scopeLabel))
            {
                return Forbid();
            }

            string currentUrl = baseUrl.TrimEnd('/') + normalizedFolder;
            var rootSubFolders = Directory.GetDirectories(basePhysicalDir)
                .Select(d => new DirectoryInfo(d))
                .Where(d => !d.Name.StartsWith("."))
                .OrderBy(d => d.Name)
                .Select(d => new
                {
                    name = d.Name,
                    path = "/" + d.Name + "/"
                })
                .ToList();

            var subFolders = Directory.GetDirectories(currentPhysicalDir)
                .Select(d => new DirectoryInfo(d))
                .Where(d => !d.Name.StartsWith("."))
                .OrderBy(d => d.Name)
                .Select(d => new
                {
                    name = d.Name,
                    path = normalizedFolder + d.Name + "/"
                })
                .ToList();

            string query = (q ?? string.Empty).Trim();
            var files = Directory.GetFiles(currentPhysicalDir)
                .Select(f => new FileInfo(f))
                .Where(f => !f.Name.StartsWith(".") && allowedSet.Contains(f.Extension))
                .Where(f => string.IsNullOrEmpty(query) || f.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(f => f.LastWriteTime)
                .Select(f => new
                {
                    name = f.Name,
                    url = currentUrl + f.Name,
                    isImage = AllowedImageExtensions.Contains(f.Extension),
                    extension = f.Extension.ToLowerInvariant(),
                    sizeBytes = f.Length,
                    sizeDisplay = FormatFileSize(f.Length),
                    modifiedAt = f.LastWriteTime.ToString("dd/MM/yyyy HH:mm")
                })
                .ToList();

            return Json(new
            {
                success = true,
                isAdmin,
                scopeLabel,
                baseUrl,
                resourceType,
                currentFolder = normalizedFolder,
                rootFolders = rootSubFolders,
                subFolders,
                files
            });
        }

        [HttpPost]
        public async Task<IActionResult> MediaUpload(string? folder = "/", string? type = "Images")
        {
            var uploadedFiles = Request.Form.Files;
            if (uploadedFiles == null || uploadedFiles.Count == 0)
            {
                return BadRequest(new { success = false, message = "Vui lòng chọn ít nhất một tệp để tải lên." });
            }

            string resourceType = NormalizeResourceType(type);
            if (!TryResolveMediaScope(folder, resourceType, out _, out string baseUrl,
                out string normalizedFolder, out string currentPhysicalDir, out var allowedSet, out _, out _))
            {
                return Forbid();
            }

            string currentUrl = baseUrl.TrimEnd('/') + normalizedFolder;
            const long maxBytes = 10 * 1024 * 1024;
            var results = new List<object>();
            var errors = new List<string>();

            foreach (var file in uploadedFiles)
            {
                if (file.Length <= 0) continue;
                if (file.Length > maxBytes)
                {
                    errors.Add($"{file.FileName}: vượt quá 10 MB.");
                    continue;
                }

                string ext = Path.GetExtension(file.FileName);
                if (string.IsNullOrEmpty(ext) || !allowedSet.Contains(ext))
                {
                    errors.Add($"{file.FileName}: định dạng không được hỗ trợ.");
                    continue;
                }

                string safeBase = SanitizeFileName(Path.GetFileNameWithoutExtension(file.FileName));
                string savedName = $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid().ToString("N")[..6]}_{safeBase}{ext.ToLowerInvariant()}";
                string fullPath = Path.Combine(currentPhysicalDir, savedName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                results.Add(new
                {
                    name = savedName,
                    url = currentUrl + savedName,
                    isImage = AllowedImageExtensions.Contains(ext),
                    sizeBytes = file.Length,
                    sizeDisplay = FormatFileSize(file.Length)
                });
            }

            if (results.Count == 0 && errors.Count > 0)
            {
                return BadRequest(new { success = false, message = string.Join(" ", errors), errors });
            }

            return Json(new { success = true, uploaded = results, errors });
        }

        [HttpPost]
        public IActionResult MediaCreateFolder(string? folder = "/", string? name = null)
        {
            string cleanName = SanitizeFolderName(name ?? string.Empty);
            if (string.IsNullOrWhiteSpace(cleanName))
            {
                return BadRequest(new { success = false, message = "Tên thư mục không hợp lệ." });
            }

            if (!TryResolveMediaScope(folder, "Files", out _, out _,
                out string normalizedFolder, out string currentPhysicalDir, out _, out _, out _))
            {
                return Forbid();
            }

            string targetDir = Path.Combine(currentPhysicalDir, cleanName);

            if (Directory.Exists(targetDir))
            {
                return Conflict(new { success = false, message = "Thư mục đã tồn tại." });
            }

            Directory.CreateDirectory(targetDir);
            return Json(new
            {
                success = true,
                folderName = cleanName,
                path = normalizedFolder + cleanName + "/"
            });
        }

        [HttpPost]
        public IActionResult MediaDelete(string? folder = "/", string? fileName = null)
        {
            string safeFile = Path.GetFileName(fileName ?? string.Empty);
            if (string.IsNullOrWhiteSpace(safeFile))
            {
                return BadRequest(new { success = false, message = "Tên tệp không hợp lệ." });
            }

            if (!TryResolveMediaScope(folder, "Files", out string basePhysicalDir, out _,
                out _, out string currentPhysicalDir, out _, out _, out _))
            {
                return Forbid();
            }

            string fullPath = Path.GetFullPath(Path.Combine(currentPhysicalDir, safeFile));

            if (!fullPath.StartsWith(Path.GetFullPath(basePhysicalDir), StringComparison.OrdinalIgnoreCase) ||
                !System.IO.File.Exists(fullPath))
            {
                return NotFound(new { success = false, message = "Không tìm thấy tệp." });
            }

            System.IO.File.Delete(fullPath);
            return Json(new { success = true });
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{Math.Max(1, bytes / 1024)} KB";
            return $"{(bytes / (1024.0 * 1024.0)):0.0} MB";
        }

        /// <summary>
        /// ASP.NET Core Native Connector cho CKFinder 2.x (hỗ trợ cả XML protocol, HTML5 Upload, QuickUpload, Thumbnail và File Manager)
        /// </summary>
        [HttpGet, HttpPost]
        [Route("FileUpload/CKFinderConnector")]
        [Route("lib/ckfinder/core/connector/aspx/connector.aspx")]
        public async Task<IActionResult> CKFinderConnector(
            string? command,
            string? type,
            string? currentFolder,
            string? NewFolderName,
            string? fileName,
            string? newFileName,
            string? FileName,
            string? CKEditorFuncNum,
            string? response_type)
        {
            string cmd = string.IsNullOrWhiteSpace(command) ? "Init" : command.Trim();
            string resourceType = NormalizeResourceType(type);
            if (!TryResolveMediaScope(currentFolder, resourceType, out string basePhysicalDir, out string baseUrl,
                out string normalizedFolder, out string currentPhysicalDir, out var allowedSet, out _, out _))
            {
                return Forbid();
            }

            string currentUrl = baseUrl.TrimEnd('/') + normalizedFolder;

            // 1. Xử lý các command trả về binary / HTML / Text (Thumbnail, DownloadFile, FileUpload, QuickUpload)
            if (string.Equals(cmd, "Thumbnail", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cmd, "DownloadFile", StringComparison.OrdinalIgnoreCase))
            {
                string targetFile = !string.IsNullOrEmpty(FileName) ? FileName : (fileName ?? "");
                targetFile = Path.GetFileName(targetFile);
                if (string.IsNullOrEmpty(targetFile)) return NotFound();

                string fullPath = Path.Combine(currentPhysicalDir, targetFile);
                if (!System.IO.File.Exists(fullPath)) return NotFound();

                string contentType = GetMimeType(Path.GetExtension(fullPath));
                if (string.Equals(cmd, "DownloadFile", StringComparison.OrdinalIgnoreCase))
                {
                    return PhysicalFile(fullPath, "application/octet-stream", targetFile);
                }
                return PhysicalFile(fullPath, contentType);
            }

            if (string.Equals(cmd, "FileUpload", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cmd, "QuickUpload", StringComparison.OrdinalIgnoreCase))
            {
                return await HandleCKFinderUpload(currentPhysicalDir, currentUrl, allowedSet, CKEditorFuncNum, response_type);
            }

            // 2. Xử lý các command trả về XML chuẩn của CKFinder 2.x
            int errorNumber = 0;
            string errorText = "";
            var connectorEl = new XElement("Connector");
            if (!string.IsNullOrEmpty(resourceType))
            {
                connectorEl.SetAttributeValue("resourceType", resourceType);
            }

            var errorEl = new XElement("Error", new XAttribute("number", 0));
            connectorEl.Add(errorEl);

            if (!string.Equals(cmd, "Init", StringComparison.OrdinalIgnoreCase))
            {
                connectorEl.Add(new XElement("CurrentFolder",
                    new XAttribute("path", normalizedFolder),
                    new XAttribute("url", currentUrl),
                    new XAttribute("acl", 255)));
            }

            try
            {
                switch (cmd)
                {
                    case "Init":
                        BuildInitXml(connectorEl);
                        break;

                    case "LoadCookies":
                        connectorEl.Add(new XElement("Cookies"));
                        break;

                    case "GetFolders":
                        var foldersEl = new XElement("Folders");
                        var subDirs = Directory.GetDirectories(currentPhysicalDir)
                            .Select(d => new DirectoryInfo(d))
                            .Where(d => !d.Name.StartsWith("."))
                            .OrderBy(d => d.Name);

                        foreach (var dir in subDirs)
                        {
                            bool hasSub = Directory.GetDirectories(dir.FullName).Any(sd => !Path.GetFileName(sd).StartsWith("."));
                            foldersEl.Add(new XElement("Folder",
                                new XAttribute("name", dir.Name),
                                new XAttribute("hasChildren", hasSub ? "true" : "false"),
                                new XAttribute("acl", 255)));
                        }
                        connectorEl.Add(foldersEl);
                        break;

                    case "GetFiles":
                        var filesEl = new XElement("Files");
                        var files = Directory.GetFiles(currentPhysicalDir)
                            .Select(f => new FileInfo(f))
                            .Where(f => !f.Name.StartsWith(".") && allowedSet.Contains(f.Extension))
                            .OrderByDescending(f => f.LastWriteTime);

                        foreach (var f in files)
                        {
                            long sizeKb = Math.Max(1, f.Length / 1024);
                            var fileNode = new XElement("File",
                                new XAttribute("name", f.Name),
                                new XAttribute("date", f.LastWriteTime.ToString("yyyyMMddHHmm")),
                                new XAttribute("size", sizeKb));

                            if (AllowedImageExtensions.Contains(f.Extension))
                            {
                                fileNode.SetAttributeValue("thumb", f.Name);
                            }
                            filesEl.Add(fileNode);
                        }
                        connectorEl.Add(filesEl);
                        break;

                    case "CreateFolder":
                        string newFolder = SanitizeFolderName(NewFolderName ?? Request.Form["NewFolderName"].FirstOrDefault() ?? "");
                        if (string.IsNullOrWhiteSpace(newFolder))
                        {
                            errorNumber = 102; // Invalid folder name
                        }
                        else
                        {
                            string targetDir = Path.Combine(currentPhysicalDir, newFolder);
                            if (Directory.Exists(targetDir))
                            {
                                errorNumber = 115; // Already exists
                            }
                            else
                            {
                                Directory.CreateDirectory(targetDir);
                                connectorEl.Add(new XElement("NewFolder", new XAttribute("name", newFolder)));
                            }
                        }
                        break;

                    case "RenameFolder":
                        string renamedFolder = SanitizeFolderName(NewFolderName ?? Request.Form["NewFolderName"].FirstOrDefault() ?? "");
                        if (normalizedFolder == "/" || string.IsNullOrWhiteSpace(renamedFolder))
                        {
                            errorNumber = 102;
                        }
                        else
                        {
                            var parentDir = Directory.GetParent(currentPhysicalDir.TrimEnd(Path.DirectorySeparatorChar));
                            if (parentDir == null)
                            {
                                errorNumber = 102;
                            }
                            else
                            {
                                string destDir = Path.Combine(parentDir.FullName, renamedFolder);
                                if (Directory.Exists(destDir))
                                {
                                    errorNumber = 115;
                                }
                                else
                                {
                                    Directory.Move(currentPhysicalDir, destDir);
                                    string parentFolderUrl = NormalizeFolderPath(Path.GetDirectoryName(normalizedFolder.TrimEnd('/'))?.Replace('\\', '/'));
                                    string newPath = parentFolderUrl + renamedFolder + "/";
                                    string newUrl = baseUrl.TrimEnd('/') + newPath;
                                    connectorEl.Add(new XElement("RenamedFolder",
                                        new XAttribute("newName", renamedFolder),
                                        new XAttribute("newPath", newPath),
                                        new XAttribute("newUrl", newUrl)));
                                }
                            }
                        }
                        break;

                    case "DeleteFolder":
                        if (normalizedFolder == "/")
                        {
                            errorNumber = 103;
                        }
                        else if (Directory.Exists(currentPhysicalDir))
                        {
                            Directory.Delete(currentPhysicalDir, true);
                        }
                        break;

                    case "RenameFile":
                        string oldName = Path.GetFileName(fileName ?? Request.Form["fileName"].FirstOrDefault() ?? "");
                        string targetNewName = Path.GetFileName(newFileName ?? Request.Form["newFileName"].FirstOrDefault() ?? "");
                        if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(targetNewName))
                        {
                            errorNumber = 102;
                        }
                        else if (!allowedSet.Contains(Path.GetExtension(targetNewName)))
                        {
                            errorNumber = 105; // Invalid extension
                        }
                        else
                        {
                            string oldPath = Path.Combine(currentPhysicalDir, oldName);
                            string newPath = Path.Combine(currentPhysicalDir, targetNewName);
                            if (!System.IO.File.Exists(oldPath))
                            {
                                errorNumber = 117; // File not found
                            }
                            else if (System.IO.File.Exists(newPath))
                            {
                                errorNumber = 115; // Already exists
                            }
                            else
                            {
                                System.IO.File.Move(oldPath, newPath);
                                connectorEl.Add(new XElement("RenamedFile",
                                    new XAttribute("name", oldName),
                                    new XAttribute("newName", targetNewName)));
                            }
                        }
                        break;

                    case "DeleteFile":
                    case "DeleteFiles":
                        int deletedCount = 0;
                        if (Request.HasFormContentType)
                        {
                            for (int i = 0; i < 100; i++)
                            {
                                string? fName = Request.Form[$"files[{i}][name]"].FirstOrDefault();
                                if (string.IsNullOrEmpty(fName)) break;
                                string? fFolder = Request.Form[$"files[{i}][folder]"].FirstOrDefault() ?? normalizedFolder;
                                string? fType = Request.Form[$"files[{i}][type]"].FirstOrDefault() ?? resourceType;
                                var (tBaseDir, _, _, _) = GetResourceTypeConfig(NormalizeResourceType(fType));
                                string targetFolderDir = ResolveSafeSubPath(tBaseDir, NormalizeFolderPath(fFolder));
                                string targetFilePath = Path.Combine(targetFolderDir, Path.GetFileName(fName));
                                if (System.IO.File.Exists(targetFilePath))
                                {
                                    System.IO.File.Delete(targetFilePath);
                                    deletedCount++;
                                }
                            }
                        }
                        if (deletedCount == 0 && !string.IsNullOrEmpty(fileName))
                        {
                            string singlePath = Path.Combine(currentPhysicalDir, Path.GetFileName(fileName));
                            if (System.IO.File.Exists(singlePath))
                            {
                                System.IO.File.Delete(singlePath);
                                deletedCount++;
                            }
                        }
                        connectorEl.Add(new XElement("DeleteFiles", new XAttribute("deleted", deletedCount)));
                        break;
                }
            }
            catch
            {
                errorNumber = 110;
                errorText = "Không thể thực hiện thao tác trên thư mục.";
            }

            errorEl.SetAttributeValue("number", errorNumber);
            if (!string.IsNullOrEmpty(errorText))
            {
                errorEl.SetAttributeValue("text", errorText);
            }

            var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), connectorEl);
            return Content(doc.ToString(), "text/xml; charset=utf-8");
        }

        /// <summary>
        /// API hỗ trợ liệt kê & tải ảnh nhanh cho CKFinder Quick Browser Modal
        /// </summary>
        [HttpGet]
        public IActionResult ListLibraryFiles(string folder = "all")
        {
            EnsureStandardUploadFolders();
            string uploadsRoot = Path.Combine(_env.WebRootPath, "uploads");
            var folders = Directory.GetDirectories(uploadsRoot)
                .Select(d => Path.GetFileName(d))
                .Where(n => !n.StartsWith(".") && !n.StartsWith("_"))
                .OrderBy(n => n)
                .ToList();

            var fileItems = new List<object>();
            var targetDirs = string.IsNullOrWhiteSpace(folder) || folder == "all"
                ? Directory.GetDirectories(uploadsRoot).Concat(new[] { uploadsRoot })
                : new[] { ResolveSafeSubPath(uploadsRoot, "/" + folder.Trim('/') + "/") };

            foreach (var dir in targetDirs.Where(Directory.Exists))
            {
                string relFolder = Path.GetRelativePath(uploadsRoot, dir).Replace('\\', '/');
                if (relFolder == ".") relFolder = "";

                foreach (var f in Directory.GetFiles(dir))
                {
                    var fi = new FileInfo(f);
                    if (fi.Name.StartsWith(".") || !AllowedFileExtensions.Contains(fi.Extension)) continue;
                    string url = string.IsNullOrEmpty(relFolder)
                        ? $"/uploads/{fi.Name}"
                        : $"/uploads/{relFolder}/{fi.Name}";

                    fileItems.Add(new
                    {
                        name = fi.Name,
                        folder = string.IsNullOrEmpty(relFolder) ? "root" : relFolder,
                        url = url,
                        isImage = AllowedImageExtensions.Contains(fi.Extension),
                        sizeKb = Math.Max(1, fi.Length / 1024),
                        updatedAt = fi.LastWriteTime.ToString("dd/MM/yyyy HH:mm"),
                        ticks = fi.LastWriteTime.Ticks
                    });
                }
            }

            return Json(new
            {
                success = true,
                folders = folders,
                files = fileItems.OrderByDescending(x => ((dynamic)x).ticks).Take(120)
            });
        }

        private async Task<IActionResult> HandleCKFinderUpload(
            string currentPhysicalDir,
            string currentUrl,
            HashSet<string> allowedSet,
            string? CKEditorFuncNum,
            string? response_type)
        {
            var file = Request.Form.Files.FirstOrDefault();
            if (file == null || file.Length == 0)
            {
                return FormatUploadResponse("", "Vui lòng chọn tệp tải lên.", "", CKEditorFuncNum, response_type);
            }

            var ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrEmpty(ext) || !allowedSet.Contains(ext))
            {
                return FormatUploadResponse("", "Định dạng tệp không hợp lệ.", "", CKEditorFuncNum, response_type);
            }

            if (file.Length > 10 * 1024 * 1024)
            {
                return FormatUploadResponse("", "Kích thước tệp vượt quá giới hạn 10MB.", "", CKEditorFuncNum, response_type);
            }

            string cleanBase = SanitizeFileName(Path.GetFileNameWithoutExtension(file.FileName));
            string savedName = $"{cleanBase}{ext.ToLowerInvariant()}";
            string fullPath = Path.Combine(currentPhysicalDir, savedName);

            int counter = 1;
            while (System.IO.File.Exists(fullPath))
            {
                savedName = $"{cleanBase}_({counter}){ext.ToLowerInvariant()}";
                fullPath = Path.Combine(currentPhysicalDir, savedName);
                counter++;
            }

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            string fileUrl = currentUrl.TrimEnd('/') + "/" + savedName;
            return FormatUploadResponse(savedName, "", fileUrl, CKEditorFuncNum, response_type);
        }

        private IActionResult FormatUploadResponse(string savedFileName, string errorMsg, string fileUrl, string? CKEditorFuncNum, string? response_type)
        {
            if (string.Equals(response_type, "txt", StringComparison.OrdinalIgnoreCase))
            {
                return Content($"{savedFileName}|{errorMsg}", "text/plain; charset=utf-8");
            }

            if (!string.IsNullOrEmpty(CKEditorFuncNum))
            {
                string script = $"<script type=\"text/javascript\">window.parent.CKEDITOR.tools.callFunction({SanitizeJs(CKEditorFuncNum)}, \"{fileUrl}\", \"{SanitizeJs(errorMsg)}\");</script>";
                return Content(script, "text/html; charset=utf-8");
            }

            string onCompleted = $"<script type=\"text/javascript\">window.parent.OnUploadCompleted(\"{SanitizeJs(savedFileName)}\", \"{SanitizeJs(errorMsg)}\");</script>";
            return Content(onCompleted, "text/html; charset=utf-8");
        }

        private void BuildInitXml(XElement connectorEl)
        {
            connectorEl.Add(new XElement("ConnectorInfo",
                new XAttribute("enabled", "true"),
                new XAttribute("s", ""),
                new XAttribute("c", ""),
                new XAttribute("thumbsEnabled", "true"),
                new XAttribute("thumbsUrl", "/uploads/_thumbs/"),
                new XAttribute("thumbsDirectAccess", "false"),
                new XAttribute("thumbsWidth", "100"),
                new XAttribute("thumbsHeight", "100"),
                new XAttribute("imgWidth", "1600"),
                new XAttribute("imgHeight", "1200"),
                new XAttribute("uploadMaxSize", "10485760"),
                new XAttribute("uploadCheckImages", "true"),
                new XAttribute("plugins", "")));

            var resourceTypesEl = new XElement("ResourceTypes");
            foreach (var rtName in new[] { "Images", "Files", "Flash" })
            {
                var (physDir, url, allowedCsv, _) = GetResourceTypeConfig(rtName);
                bool hasChildren = Directory.Exists(physDir) && Directory.GetDirectories(physDir).Any(d => !Path.GetFileName(d).StartsWith("."));
                resourceTypesEl.Add(new XElement("ResourceType",
                    new XAttribute("name", rtName),
                    new XAttribute("url", url),
                    new XAttribute("allowedExtensions", allowedCsv),
                    new XAttribute("deniedExtensions", ""),
                    new XAttribute("maxSize", "10485760"),
                    new XAttribute("hasChildren", hasChildren ? "true" : "false"),
                    new XAttribute("acl", 255),
                    new XAttribute("hash", rtName.ToLowerInvariant() + "_v1")));
            }
            connectorEl.Add(resourceTypesEl);
        }

        private void EnsureStandardUploadFolders()
        {
            string uploadsRoot = Path.Combine(_env.WebRootPath, "uploads");
            foreach (var sub in new[] { "blog", "banners", "companies", "partners", "avatars", "certificates", "cvs", "files" })
            {
                string path = Path.Combine(uploadsRoot, sub);
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
            }
        }

        private (string PhysicalDir, string BaseUrl, string AllowedExtensionsCsv, HashSet<string> AllowedSet) GetResourceTypeConfig(string resourceType)
        {
            string uploadsRoot = Path.Combine(_env.WebRootPath, "uploads");
            if (string.Equals(resourceType, "Files", StringComparison.OrdinalIgnoreCase))
            {
                return (uploadsRoot, "/uploads", "7z,bmp,csv,doc,docx,gif,gz,jpeg,jpg,mp3,mp4,pdf,png,ppt,pptx,rar,rtf,svg,txt,webp,xls,xlsx,zip", AllowedFileExtensions);
            }
            if (string.Equals(resourceType, "Flash", StringComparison.OrdinalIgnoreCase))
            {
                return (uploadsRoot, "/uploads", "mp4", AllowedFileExtensions);
            }
            return (uploadsRoot, "/uploads", "bmp,gif,ico,jpeg,jpg,png,svg,webp", AllowedImageExtensions);
        }

        private static string NormalizeResourceType(string? type)
        {
            if (string.Equals(type, "Files", StringComparison.OrdinalIgnoreCase)) return "Files";
            if (string.Equals(type, "Flash", StringComparison.OrdinalIgnoreCase)) return "Flash";
            return "Images";
        }

        private static string NormalizeFolderPath(string? currentFolder)
        {
            if (string.IsNullOrWhiteSpace(currentFolder)) return "/";
            string clean = currentFolder.Replace('\\', '/').Trim();
            while (clean.Contains("..")) clean = clean.Replace("..", "");
            while (clean.Contains("//")) clean = clean.Replace("//", "/");
            if (!clean.StartsWith("/")) clean = "/" + clean;
            if (!clean.EndsWith("/")) clean += "/";
            return clean;
        }

        private static string ResolveSafeSubPath(string basePhysicalDir, string normalizedFolder)
        {
            string relative = normalizedFolder.Trim('/');
            if (string.IsNullOrEmpty(relative)) return basePhysicalDir;

            string combined = Path.GetFullPath(Path.Combine(basePhysicalDir, relative.Replace('/', Path.DirectorySeparatorChar)));
            string fullBase = Path.GetFullPath(basePhysicalDir);
            if (!combined.StartsWith(fullBase, StringComparison.OrdinalIgnoreCase))
            {
                return fullBase;
            }
            return combined;
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "file";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (var ch in name.Trim())
            {
                if (Array.IndexOf(invalid, ch) >= 0 || ch == '#' || ch == '%' || ch == '&' || ch == '?')
                    sb.Append('_');
                else
                    sb.Append(ch);
            }
            return sb.Length > 0 ? sb.ToString() : "file";
        }

        private static string SanitizeFolderName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            var invalid = Path.GetInvalidPathChars().Concat(Path.GetInvalidFileNameChars()).Distinct().ToArray();
            var cleaned = new string(name.Trim().Where(c => Array.IndexOf(invalid, c) < 0 && c != '.' && c != '/' && c != '\\').ToArray());
            return cleaned;
        }

        private static string SanitizeJs(string? input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("'", "\\'").Replace("\r", "").Replace("\n", "");
        }

        private static string GetMimeType(string ext)
        {
            return ext.ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".svg" => "image/svg+xml",
                ".bmp" => "image/bmp",
                ".pdf" => "application/pdf",
                _ => "application/octet-stream"
            };
        }
    }
}
