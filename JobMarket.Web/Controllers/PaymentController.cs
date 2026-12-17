using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using JobMarket.BLL.Services;
using JobMarket.Models.Entities;
using JobMarket.DAL.Data;
using JobMarket.Web.Services;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace JobMarket.Web.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly UserService _userService;
        private readonly JobMarketDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;
        private readonly NotificationService _notificationService;
        private static readonly ConcurrentDictionary<string, byte> _processedTxnRefs = new();

        public PaymentController(
            UserService userService,
            JobMarketDbContext context,
            IConfiguration configuration,
            EmailService emailService,
            NotificationService notificationService)
        {
            _userService = userService;
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
            _notificationService = notificationService;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("UserID");
            return userIdClaim != null ? int.Parse(userIdClaim.Value) : 0;
        }

        // GET: /Payment?planId=1
        public async Task<IActionResult> Index(int planId = 1)
        {
            var plan = await _context.SubscriptionPlans.FindAsync(planId);
            if (plan == null) return NotFound();

            var userId = GetCurrentUserId();
            var user = await _userService.GetByIdAsync(userId);

            // Kiểm tra quy tắc: Không cho phép đổi từ gói lớn xuống gói nhỏ hơn
            if (user != null && user.HasActivePremium)
            {
                var latestTransaction = await _context.Transactions
                    .Include(t => t.Plan)
                    .Where(t => t.UserID == userId && t.Status == "Completed")
                    .OrderByDescending(t => t.CreatedAt)
                    .FirstOrDefaultAsync();

                decimal currentPrice = latestTransaction?.Plan?.Price ?? 0;
                if (latestTransaction == null)
                {
                    var fallbackPlanId = (user.Role == "Employer") ? 2 : 1;
                    var fallbackPlan = await _context.SubscriptionPlans.FindAsync(fallbackPlanId);
                    currentPrice = fallbackPlan?.Price ?? 0;
                }

                if (plan.Price <= currentPrice)
                {
                    TempData["ErrorMessage"] = "Bạn đang sử dụng gói này hoặc gói cao hơn rồi, không cần đăng ký lại!";
                    return RedirectToAction("Index", "Premium");
                }
            }

            ViewBag.Plan = plan;
            ViewBag.User = user;
            ViewBag.OrderId = "JM" + DateTime.Now.ToString("yyyyMMddHHmmss");
            
            return View();
        }

        // POST: /Payment/CreatePaymentUrl
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePaymentUrl(int planId, string? bankCode)
        {
            var userId = GetCurrentUserId();
            if (userId == 0) return RedirectToAction("Login", "Account");

            var plan = await _context.SubscriptionPlans.FindAsync(planId);
            if (plan == null) return NotFound();

            var currentUser = await _userService.GetByIdAsync(userId);
            if (currentUser != null && currentUser.HasActivePremium)
            {
                var latestTx = await _context.Transactions
                    .Include(t => t.Plan)
                    .Where(t => t.UserID == userId && t.Status == "Completed")
                    .OrderByDescending(t => t.CreatedAt)
                    .FirstOrDefaultAsync();
                decimal curPrice = latestTx?.Plan?.Price ?? 0;
                if (latestTx == null)
                {
                    var fbPlan = await _context.SubscriptionPlans.FindAsync(currentUser.Role == "Employer" ? 2 : 1);
                    curPrice = fbPlan?.Price ?? 0;
                }
                if (plan.Price <= curPrice)
                {
                    TempData["ErrorMessage"] = "Bạn đang sử dụng gói này hoặc gói cao hơn rồi!";
                    return RedirectToAction("Index", "Premium");
                }
            }

            var vnpayConfig = _configuration.GetSection("VnPay");
            var vnp_Url = vnpayConfig["BaseUrl"] ?? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
            var vnp_TmnCode = vnpayConfig["TmnCode"] ?? "";
            var vnp_HashSecret = vnpayConfig["HashSecret"] ?? "";
            var vnp_Version = vnpayConfig["Version"] ?? "2.1.0";
            var vnp_Command = vnpayConfig["Command"] ?? "pay";
            var vnp_CurrCode = vnpayConfig["CurrCode"] ?? "VND";
            var vnp_Locale = vnpayConfig["Locale"] ?? "vn";

            var vnpay = new VnPayLibrary();

            // Mã tham chiếu giao dịch: JM_{userId}_{planId}_{timestamp}
            var txnRef = $"JM_{userId}_{planId}_{DateTime.Now.Ticks}";

            // Số tiền tính theo đơn vị đồng x 100
            long amount = (long)(plan.Price * 100);

            vnpay.AddRequestData("vnp_Version", vnp_Version);
            vnpay.AddRequestData("vnp_Command", vnp_Command);
            vnpay.AddRequestData("vnp_TmnCode", vnp_TmnCode);
            vnpay.AddRequestData("vnp_Amount", amount.ToString());
            vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
            vnpay.AddRequestData("vnp_CurrCode", vnp_CurrCode);
            vnpay.AddRequestData("vnp_IpAddr", VnPayLibrary.GetIpAddress(HttpContext));
            vnpay.AddRequestData("vnp_Locale", vnp_Locale);
            vnpay.AddRequestData("vnp_OrderInfo", $"Thanh toan goi {plan.Name} JobMarket - Don hang {txnRef}");
            vnpay.AddRequestData("vnp_OrderType", "other");

            var returnUrl = $"{Request.Scheme}://{Request.Host}/Payment/VnPayReturn";
            vnpay.AddRequestData("vnp_ReturnUrl", returnUrl);
            vnpay.AddRequestData("vnp_TxnRef", txnRef);
            vnpay.AddRequestData("vnp_ExpireDate", DateTime.Now.AddMinutes(15).ToString("yyyyMMddHHmmss"));

            // Nếu người dùng chọn ngân hàng cụ thể
            if (!string.IsNullOrEmpty(bankCode))
            {
                vnpay.AddRequestData("vnp_BankCode", bankCode);
            }

            // Tạo bản ghi Pending với TxnRef để đối soát IPN & Return URL
            _context.Transactions.Add(new Transaction
            {
                UserID = userId,
                PlanID = plan.PlanID,
                Amount = plan.Price,
                Status = "Pending",
                PaymentMethod = "VNPay",
                TxnRef = txnRef,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            var paymentUrl = vnpay.CreateRequestUrl(vnp_Url, vnp_HashSecret);
            return Redirect(paymentUrl);
        }

        private async Task<(string RspCode, string Message)> ConfirmSuccessfulTransactionAsync(
            string txnRef, int userId, SubscriptionPlan plan, decimal amount, string transactionNo, string bankCode)
        {
            if (amount > 0 && amount != plan.Price)
                return ("04", "Invalid amount");

            var existing = !string.IsNullOrWhiteSpace(txnRef)
                ? await _context.Transactions.FirstOrDefaultAsync(t => t.TxnRef == txnRef)
                : null;

            if (existing != null && existing.Status == "Completed")
                return ("02", "Order already confirmed");

            string lockKey = !string.IsNullOrWhiteSpace(txnRef) ? txnRef : $"JM_{userId}_{plan.PlanID}_{transactionNo}";
            if (!_processedTxnRefs.TryAdd(lockKey, 0))
                return ("02", "Order already confirmed");

            decimal paidAmount = amount > 0 ? amount : plan.Price;
            await _userService.UpgradeToPremiumAsync(userId, plan.DurationDays);

            if (existing != null)
            {
                existing.Status = "Completed";
                existing.Amount = paidAmount;
            }
            else
            {
                _context.Transactions.Add(new Transaction
                {
                    UserID = userId,
                    PlanID = plan.PlanID,
                    Amount = paidAmount,
                    Status = "Completed",
                    PaymentMethod = "VNPay",
                    TxnRef = txnRef,
                    CreatedAt = DateTime.Now
                });
            }
            await _context.SaveChangesAsync();

            var updatedUser = await _userService.GetByIdAsync(userId);
            if (updatedUser != null && !string.IsNullOrWhiteSpace(updatedUser.Email))
            {
                await _emailService.SendPremiumReceiptEmailAsync(
                    updatedUser.Email,
                    updatedUser.FullName,
                    plan.Name,
                    paidAmount,
                    plan.DurationDays,
                    updatedUser.PremiumExpirationDate,
                    transactionNo,
                    bankCode);
            }
            return ("00", "Confirm Success");
        }

        // GET: /Payment/VnPayIpn (Server-to-Server callback theo chuẩn VNPay)
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> VnPayIpn()
        {
            var vnpay = new VnPayLibrary();
            foreach (var (key, value) in Request.Query)
            {
                if (!string.IsNullOrEmpty(key) && key.StartsWith("vnp_"))
                    vnpay.AddResponseData(key, value.ToString());
            }

            var vnp_HashSecret = _configuration["VnPay:HashSecret"] ?? "";
            var vnp_SecureHash = Request.Query["vnp_SecureHash"].ToString();
            if (!vnpay.ValidateSignature(vnp_SecureHash, vnp_HashSecret))
                return Json(new { RspCode = "97", Message = "Invalid signature" });

            var vnp_ResponseCode = vnpay.GetResponseData("vnp_ResponseCode");
            var vnp_TransactionNo = vnpay.GetResponseData("vnp_TransactionNo");
            var vnp_TxnRef = vnpay.GetResponseData("vnp_TxnRef");
            var vnp_AmountStr = vnpay.GetResponseData("vnp_Amount");
            var vnp_BankCode = vnpay.GetResponseData("vnp_BankCode");

            decimal amount = long.TryParse(vnp_AmountStr, out var rawAmount) ? rawAmount / 100m : 0;
            int userId = 0, planId = 0;
            var parts = vnp_TxnRef.Split('_');
            if (parts.Length >= 3)
            {
                int.TryParse(parts[1], out userId);
                int.TryParse(parts[2], out planId);
            }

            var plan = await _context.SubscriptionPlans.FindAsync(planId);
            if (userId <= 0 || plan == null)
                return Json(new { RspCode = "01", Message = "Order not found" });

            if (vnp_ResponseCode == "00")
            {
                var (rspCode, msg) = await ConfirmSuccessfulTransactionAsync(vnp_TxnRef, userId, plan, amount, vnp_TransactionNo, vnp_BankCode);
                return Json(new { RspCode = rspCode, Message = msg });
            }

            var pending = await _context.Transactions.FirstOrDefaultAsync(t => t.TxnRef == vnp_TxnRef && t.Status == "Pending");
            if (pending != null)
            {
                pending.Status = "Failed";
                await _context.SaveChangesAsync();
            }
            return Json(new { RspCode = "00", Message = "Confirm Success" });
        }

        // GET: /Payment/VnPayReturn
        [HttpGet]
        public async Task<IActionResult> VnPayReturn()
        {
            var vnpay = new VnPayLibrary();
            foreach (var (key, value) in Request.Query)
            {
                if (!string.IsNullOrEmpty(key) && key.StartsWith("vnp_"))
                {
                    vnpay.AddResponseData(key, value.ToString());
                }
            }

            var vnp_HashSecret = _configuration["VnPay:HashSecret"] ?? "";
            var vnp_SecureHash = Request.Query["vnp_SecureHash"].ToString();
            var checkSignature = vnpay.ValidateSignature(vnp_SecureHash, vnp_HashSecret);

            var vnp_ResponseCode = vnpay.GetResponseData("vnp_ResponseCode");
            var vnp_TransactionNo = vnpay.GetResponseData("vnp_TransactionNo");
            var vnp_TxnRef = vnpay.GetResponseData("vnp_TxnRef");
            var vnp_AmountStr = vnpay.GetResponseData("vnp_Amount");
            var vnp_BankCode = vnpay.GetResponseData("vnp_BankCode");
            var vnp_PayDateStr = vnpay.GetResponseData("vnp_PayDate");
            var vnp_OrderInfo = vnpay.GetResponseData("vnp_OrderInfo");

            decimal amount = 0;
            if (long.TryParse(vnp_AmountStr, out var rawAmount))
            {
                amount = rawAmount / 100;
            }

            // Phân tích txnRef: JM_{userId}_{planId}_{ticks}
            int userId = 0;
            int planId = 1;
            if (!string.IsNullOrEmpty(vnp_TxnRef))
            {
                var parts = vnp_TxnRef.Split('_');
                if (parts.Length >= 3)
                {
                    int.TryParse(parts[1], out userId);
                    int.TryParse(parts[2], out planId);
                }
            }

            if (userId == 0)
            {
                userId = GetCurrentUserId();
            }

            var plan = await _context.SubscriptionPlans.FindAsync(planId);

            // Định dạng ngày thanh toán
            string formattedPayDate = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            if (!string.IsNullOrEmpty(vnp_PayDateStr) && vnp_PayDateStr.Length == 14)
            {
                if (DateTime.TryParseExact(vnp_PayDateStr, "yyyyMMddHHmmss", null, System.Globalization.DateTimeStyles.None, out var parsedDate))
                {
                    formattedPayDate = parsedDate.ToString("dd/MM/yyyy HH:mm:ss");
                }
            }

            if (checkSignature && vnp_ResponseCode == "00")
            {
                if (userId > 0 && plan != null)
                {
                    var (rspCode, _) = await ConfirmSuccessfulTransactionAsync(vnp_TxnRef, userId, plan, amount, vnp_TransactionNo, vnp_BankCode);
                    if (rspCode == "04")
                    {
                        ViewBag.IsSuccess = false;
                        ViewBag.Message = "Số tiền thanh toán không khớp với giá gói dịch vụ!";
                        return View("VnPayReturn");
                    }
                }

                ViewBag.IsSuccess = true;
                ViewBag.Message = "Giao dịch thanh toán thành công!";
            }
            else
            {
                // Giao dịch thất bại hoặc chữ ký không hợp lệ
                if (userId > 0 && plan != null)
                {
                    var transaction = new Transaction
                    {
                        UserID = userId,
                        PlanID = plan.PlanID,
                        Amount = amount > 0 ? amount : plan.Price,
                        Status = "Failed",
                        PaymentMethod = "VNPay",
                        CreatedAt = DateTime.Now
                    };
                    _context.Transactions.Add(transaction);
                    await _context.SaveChangesAsync();
                }

                ViewBag.IsSuccess = false;
                ViewBag.Message = !checkSignature 
                    ? "Chữ ký bảo mật không hợp lệ (Dữ liệu có thể bị can thiệp)!" 
                    : GetVnPayErrorMessage(vnp_ResponseCode);
            }

            ViewBag.TransactionNo = vnp_TransactionNo;
            ViewBag.TxnRef = vnp_TxnRef;
            ViewBag.Amount = amount;
            ViewBag.BankCode = vnp_BankCode;
            ViewBag.PayDate = formattedPayDate;
            ViewBag.OrderInfo = vnp_OrderInfo;
            ViewBag.PlanName = plan?.Name ?? "Gói Premium";
            ViewBag.DurationDays = plan?.DurationDays ?? 30;

            return View("VnPayReturn");
        }

        private string GetVnPayErrorMessage(string responseCode)
        {
            return responseCode switch
            {
                "00" => "Giao dịch thành công.",
                "07" => "Trừ tiền thành công. Giao dịch bị nghi ngờ (liên quan tới lừa đảo, giao dịch bất thường).",
                "09" => "Thẻ/Tài khoản của bạn chưa đăng ký dịch vụ Internet Banking.",
                "10" => "Xác thực thông tin thẻ/tài khoản không đúng quá 3 lần.",
                "11" => "Đã hết hạn chờ thanh toán. Vui lòng thực hiện lại giao dịch.",
                "12" => "Thẻ/Tài khoản của bạn đang bị khóa.",
                "13" => "Nhập sai mật khẩu xác thực giao dịch (OTP).",
                "24" => "Giao dịch đã bị hủy bởi người dùng.",
                "51" => "Tài khoản của bạn không đủ số dư để thực hiện giao dịch.",
                "65" => "Tài khoản của bạn đã vượt quá hạn mức giao dịch trong ngày.",
                "75" => "Ngân hàng thanh toán đang bảo trì.",
                "79" => "Nhập sai mật khẩu thanh toán quá số lần quy định.",
                _ => $"Giao dịch thanh toán không thành công (Mã phản hồi: {responseCode})."
            };
        }
    }
}

