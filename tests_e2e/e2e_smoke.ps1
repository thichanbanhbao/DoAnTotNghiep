# E2E smoke test cho JobMarket chạy trên web thật (SQL Server thật).
# Dùng: .\tests_e2e\e2e_smoke.ps1 [-BaseUrl http://localhost:5199]
param([string]$BaseUrl = "http://localhost:5199")
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = "Continue"
$script:pass = 0; $script:fail = 0; $script:failures = @()

function Get-Token($html) {
    $m = [regex]::Match($html, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if ($m.Success) { return $m.Groups[1].Value }
    $m = [regex]::Match($html, 'value="([^"]+)"[^>]*name="__RequestVerificationToken"')
    if ($m.Success) { return $m.Groups[1].Value }
    return $null
}

function Test-Page($name, $session, $path, [int[]]$ok = @(200), [string[]]$mustContain = @()) {
    try {
        $r = Invoke-WebRequest -Uri "$BaseUrl$path" -WebSession $session -MaximumRedirection 0 -SkipHttpErrorCheck -UseBasicParsing -TimeoutSec 60
        $code = [int]$r.StatusCode
        $body = [string]$r.Content
        $bad = $null
        if ($ok -notcontains $code) { $bad = "HTTP $code (mong $($ok -join '/'))" }
        elseif ($code -eq 200 -and $body -match 'An unhandled exception occurred|DeveloperExceptionPage|InvalidOperationException|SqlException|NullReferenceException|Razor|CompileException') { $bad = "Trang chứa dấu hiệu lỗi runtime" }
        else { foreach ($s in $mustContain) { if ($body -notmatch [regex]::Escape($s)) { $bad = "Thiếu nội dung '$s'"; break } } }
        if ($bad) { $script:fail++; $script:failures += "[$name] $path -> $bad"; Write-Host "  FAIL [$name] $path -> $bad" -ForegroundColor Red }
        else { $script:pass++; Write-Host "  ok   [$name] $path ($code)" -ForegroundColor DarkGreen }
        return $r
    } catch {
        $script:fail++; $script:failures += "[$name] $path -> EXC $($_.Exception.Message)"
        Write-Host "  FAIL [$name] $path -> $($_.Exception.Message)" -ForegroundColor Red
    }
}

function Test-Json($name, $session, $path, $method = "GET", $body = $null, $token = $null, [string]$expectProp = $null) {
    try {
        $h = @{ "X-Requested-With" = "XMLHttpRequest" }
        if ($token) { $h["RequestVerificationToken"] = $token; $h["X-CSRF-TOKEN"] = $token }
        $p = @{ Uri = "$BaseUrl$path"; Method = $method; WebSession = $session; Headers = $h; SkipHttpErrorCheck = $true; UseBasicParsing = $true; MaximumRedirection = 0; TimeoutSec = 90 }
        if ($body) { $p.Body = ($body | ConvertTo-Json -Depth 6); $p.ContentType = "application/json" }
        $r = Invoke-WebRequest @p
        $code = [int]$r.StatusCode
        $bad = $null
        if ($code -ne 200) { $bad = "HTTP $code" }
        elseif ($expectProp -and ([string]$r.Content) -notmatch $expectProp) { $bad = "JSON thiếu '$expectProp'" }
        if ($bad) { $script:fail++; $script:failures += "[$name] $method $path -> $bad"; Write-Host "  FAIL [$name] $method $path -> $bad" -ForegroundColor Red }
        else { $script:pass++; Write-Host "  ok   [$name] $method $path ($code)" -ForegroundColor DarkGreen }
        return $r
    } catch {
        $script:fail++; $script:failures += "[$name] $method $path -> EXC $($_.Exception.Message)"
        Write-Host "  FAIL [$name] $method $path -> $($_.Exception.Message)" -ForegroundColor Red
    }
}

function Login($loginPath, $email, $password) {
    $s = $null
    $r = Invoke-WebRequest -Uri "$BaseUrl$loginPath" -SessionVariable s -UseBasicParsing -TimeoutSec 60
    $tok = Get-Token $r.Content
    $form = @{ Username = $email; Password = $password; RememberMe = "false"; __RequestVerificationToken = $tok }
    $p = Invoke-WebRequest -Uri "$BaseUrl$loginPath" -Method Post -Body $form -WebSession $s -MaximumRedirection 0 -SkipHttpErrorCheck -UseBasicParsing -TimeoutSec 60
    $ok = ([int]$p.StatusCode -eq 302)
    if ($ok) { $script:pass++; Write-Host "  ok   login $email" -ForegroundColor DarkGreen }
    else { $script:fail++; $script:failures += "login $email -> HTTP $([int]$p.StatusCode)"; Write-Host "  FAIL login $email -> HTTP $([int]$p.StatusCode)" -ForegroundColor Red }
    return $s
}

Write-Host "=== 1. KHÁCH (ẩn danh) ===" -ForegroundColor Cyan
$anon = New-Object Microsoft.PowerShell.Commands.WebRequestSession
foreach ($p in "/", "/Job", "/Blog", "/Blog?category=Phỏng vấn", "/Blog?category=Góc chuyên gia", "/CV/Templates", "/CompanyDirectory", "/Tool/Salary", "/Tool/Tax", "/Tool/Quiz", "/Employer", "/Account/Login", "/Account/Register", "/Account/EmployerLogin", "/Account/EmployerRegister", "/Account/ForgotPassword", "/AdminAccount/Login", "/Premium", "/Home/Privacy") { Test-Page "guest" $anon $p | Out-Null }
$home = Invoke-WebRequest -Uri "$BaseUrl/Job" -WebSession $anon -UseBasicParsing -SkipHttpErrorCheck
$jobId = ([regex]::Match($home.Content, '/Job/Detail/(\d+)')).Groups[1].Value
if ($jobId) { Test-Page "guest" $anon "/Job/Detail/$jobId" | Out-Null }
$blogHtml = (Invoke-WebRequest -Uri "$BaseUrl/Blog" -WebSession $anon -UseBasicParsing -SkipHttpErrorCheck).Content
$postId = ([regex]::Match($blogHtml, '/Blog/Detail/(\d+)')).Groups[1].Value
if ($postId) { Test-Page "guest" $anon "/Blog/Detail/$postId" | Out-Null }
$coHtml = (Invoke-WebRequest -Uri "$BaseUrl/CompanyDirectory" -WebSession $anon -UseBasicParsing -SkipHttpErrorCheck).Content
$coId = ([regex]::Match($coHtml, '/CompanyDirectory/Detail/(\d+)')).Groups[1].Value
if ($coId) { Test-Page "guest" $anon "/CompanyDirectory/Detail/$coId" | Out-Null }
# Trang cần đăng nhập phải chuyển hướng (302)
foreach ($p in "/CV/Manage", "/Job/Posted", "/Admin", "/Chat", "/Profile", "/CandidateAI") { Test-Page "guest-protected" $anon $p @(302) | Out-Null }

Write-Host "=== 2. ỨNG VIÊN ===" -ForegroundColor Cyan
$cand = Login "/Account/Login" "nam.dotnet@gmail.com" "123456"
foreach ($p in "/", "/Job", "/CV/Manage", "/CV/Create", "/CV/Create?templateId=2&color=%231e293b&industry=it", "/CV/Templates", "/Job/Applied", "/Job/Saved", "/CandidateAI", "/CandidateAI/Top", "/Chat", "/Profile", "/Notification", "/CompanyDirectory", "/Blog") { Test-Page "candidate" $cand $p | Out-Null }
foreach ($p in "/Job/Posted", "/Admin", "/Ats/Board/1") { Test-Page "candidate-forbidden" $cand $p @(302, 403) | Out-Null }
Test-Json "candidate" $cand "/Chat/UnreadCount" "GET" $null $null "count" | Out-Null
Test-Json "candidate" $cand "/Notification/GetNotifications" "GET" $null $null "success" | Out-Null
Test-Json "candidate" $cand "/CV/GetMyResumes" "GET" $null $null "success" | Out-Null
Test-Json "candidate" $cand "/CandidateAI/TopJson" "GET" $null $null "" | Out-Null
$mng = Invoke-WebRequest -Uri "$BaseUrl/CV/Manage" -WebSession $cand -UseBasicParsing -SkipHttpErrorCheck
$resumeId = ([regex]::Match($mng.Content, '/CV/Create/?\?id=(\d+)|asp-route-id="(\d+)"|cv-card-(\d+)')).Groups | Where-Object { $_.Success -and $_.Name -ne "0" } | Select-Object -First 1 -ExpandProperty Value
if ($resumeId) {
    Test-Page "candidate" $cand "/CV/Create?id=$resumeId" | Out-Null
    Test-Page "candidate" $cand "/CV/View/$resumeId" | Out-Null
    Test-Json "candidate" $cand "/CandidateAI/HealthJson?resumeId=$resumeId" "GET" $null $null "" | Out-Null
}

Write-Host "=== 3. NHÀ TUYỂN DỤNG ===" -ForegroundColor Cyan
$emp = Login "/Account/EmployerLogin" "hr@viettel.com.vn" "123456"
foreach ($p in "/Employer", "/Job/Posted", "/Job/Create", "/Company/Profile", "/Chat", "/Profile", "/Notification", "/CompanyDirectory") { Test-Page "employer" $emp $p | Out-Null }
foreach ($p in "/CV/Manage", "/Admin", "/CandidateAI") { Test-Page "employer-forbidden" $emp $p @(302, 403) | Out-Null }
$posted = Invoke-WebRequest -Uri "$BaseUrl/Job/Posted" -WebSession $emp -UseBasicParsing -SkipHttpErrorCheck
$myJob = ([regex]::Match($posted.Content, '/Ats/Board/(\d+)')).Groups[1].Value
if (-not $myJob) { $myJob = ([regex]::Match($posted.Content, '/Job/(?:Manage|Applicants|Edit)/(\d+)')).Groups[1].Value }
if ($myJob) {
    foreach ($p in "/Ats/Board/$myJob", "/Job/Applicants/$myJob", "/Job/Manage/$myJob", "/Job/Edit/$myJob", "/Ats/Export?jobId=$myJob&format=csv", "/Ats/Export?jobId=$myJob&format=xlsx") { Test-Page "employer" $emp $p | Out-Null }
} else { Write-Host "  (Không tìm thấy tin tuyển dụng của HR này)" -ForegroundColor Yellow }
Test-Json "employer" $emp "/Chat/UnreadCount" "GET" $null $null "count" | Out-Null

Write-Host "=== 4. ADMIN ===" -ForegroundColor Cyan
$adm = Login "/AdminAccount/Login" "admin@jobmarket.com" "123456"
foreach ($p in "/Admin", "/AdminUser", "/AdminJob", "/AdminReport", "/AdminCompany", "/AdminRevenue", "/AdminRevenue/Transactions", "/AdminRevenue/Plans", "/AdminBanner", "/AdminPartner", "/AdminBlog", "/AdminBlog/Create", "/AdminMarketing", "/AdminAudit", "/AdminReview") { Test-Page "admin" $adm $p | Out-Null }
foreach ($p in "/AdminExport/Revenue", "/AdminExport/Users", "/AdminAudit/Export") { Test-Page "admin-export" $adm $p @(200, 404) | Out-Null }
foreach ($p in "/Job/Posted", "/CV/Manage") { Test-Page "admin-forbidden" $adm $p @(302, 403) | Out-Null }

Write-Host ""
Write-Host "=============== TỔNG KẾT E2E ===============" -ForegroundColor Cyan
Write-Host "Đạt: $script:pass   Lỗi: $script:fail"
if ($script:fail -gt 0) { $script:failures | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }; Write-Host "KẾT QUẢ: ĐỎ" -ForegroundColor Red; exit 1 }
Write-Host "KẾT QUẢ: XANH" -ForegroundColor Green; exit 0
