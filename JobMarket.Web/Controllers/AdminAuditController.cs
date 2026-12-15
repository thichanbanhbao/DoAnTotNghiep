using System.Text;
using JobMarket.DAL.Data;
using JobMarket.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JobMarket.Web.Controllers
{
    /// <summary>Tiện ích CSV (UTF-8 BOM để Excel đọc đúng tiếng Việt, chống CSV injection).</summary>
    public static class CsvUtil
    {
        public static string Cell(object? v)
        {
            var s = v switch
            {
                null => "",
                DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss"),
                decimal m => m.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                _ => v.ToString() ?? ""
            };
            if (s.Length > 0 && (s[0] == '=' || s[0] == '+' || s[0] == '-' || s[0] == '@')) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        public static byte[] Build(string[] header, IEnumerable<object?[]> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", header.Select(h => Cell(h))));
            foreach (var r in rows) sb.AppendLine(string.Join(",", r.Select(Cell)));
            return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }
    }

    [Authorize(Roles = "Admin")]
    public class AdminAuditController : Controller
    {
        private readonly JobMarketDbContext _context;
        private const int PageSize = 20;

        public AdminAuditController(JobMarketDbContext context)
        {
            _context = context;
        }

        private IQueryable<AuditLog> Filter(string? q, string? act, DateTime? from, DateTime? to)
        {
            var query = _context.AuditLogs.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(a => (a.UserName != null && a.UserName.Contains(q)) ||
                                         (a.Details != null && a.Details.Contains(q)) ||
                                         (a.IP != null && a.IP.Contains(q)) ||
                                         (a.Entity != null && a.Entity.Contains(q)));
            }
            if (!string.IsNullOrWhiteSpace(act)) query = query.Where(a => a.Action == act);
            if (from.HasValue) query = query.Where(a => a.CreatedAt >= from.Value.Date);
            if (to.HasValue) query = query.Where(a => a.CreatedAt < to.Value.Date.AddDays(1));
            return query;
        }

        public async Task<IActionResult> Index(string? q, string? act, DateTime? from, DateTime? to, int page = 1)
        {
            if (page < 1) page = 1;
            var query = Filter(q, act, from, to);
            int total = await query.CountAsync();
            var items = await query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.AuditLogID)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.Actions = await _context.AuditLogs.AsNoTracking().Select(a => a.Action).Distinct().OrderBy(a => a).ToListAsync();
            ViewBag.Q = q; ViewBag.Act = act; ViewBag.From = from?.ToString("yyyy-MM-dd"); ViewBag.To = to?.ToString("yyyy-MM-dd");
            ViewBag.Page = page; ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize)); ViewBag.Total = total;
            return View(items);
        }

        public async Task<IActionResult> Export(string? q, string? act, DateTime? from, DateTime? to)
        {
            var rows = await Filter(q, act, from, to).OrderByDescending(a => a.CreatedAt).Take(50000).ToListAsync();
            var bytes = CsvUtil.Build(
                new[] { "ID", "Thời gian", "UserID", "Người thực hiện", "Hành động", "Đối tượng", "Chi tiết", "IP" },
                rows.Select(a => new object?[] { a.AuditLogID, a.CreatedAt, a.UserID, a.UserName, a.Action, a.Entity, a.Details, a.IP }));
            return File(bytes, "text/csv; charset=utf-8", $"audit-log-{DateTime.Now:yyyyMMdd-HHmm}.csv");
        }
    }
}
