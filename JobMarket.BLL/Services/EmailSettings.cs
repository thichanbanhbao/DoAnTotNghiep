namespace JobMarket.BLL.Services
{
    public class EmailSettings
    {
        public string SmtpServer { get; set; } = "smtp.gmail.com";
        public int SmtpPort { get; set; } = 587;
        public string SenderName { get; set; } = "JobMarket Career";
        public string SenderEmail { get; set; } = "noreply@jobmarket.vn";
        public string Password { get; set; } = "";
        public bool EnableSsl { get; set; } = true;
    }
}
