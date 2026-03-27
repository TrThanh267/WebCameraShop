namespace AssigmentC4_TrinhHuuThanh.Middlewares
{
    public class SessionTimeoutMiddleware
    {
        private readonly RequestDelegate _next;

        // Các path không cần check session
        private static readonly string[] PublicPaths = new[]
        {
            "/Account/Login",
            "/Account/Register",
            "/Account/Logout",
            "/Account/AccessDenied",
            "/Home/Index",
            "/Home/Details",
            "/Cart/GetCartCount",
            "/Chat/",
            "/css/", "/js/", "/lib/", "/images/", "/favicon"
        };

        public SessionTimeoutMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? "";

            // Bỏ qua các path public
            bool isPublic = PublicPaths.Any(p =>
                path.StartsWith(p, StringComparison.OrdinalIgnoreCase));

            if (!isPublic)
            {
                // Các trang cần đăng nhập: LichSuDonHang, Admin, Cart (checkout), ...
                bool requireLogin =
                    path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/Home/LichSuDonHang", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/Cart/Checkout", StringComparison.OrdinalIgnoreCase);

                if (requireLogin)
                {
                    var userId = context.Session.GetInt32("NguoiDungID");
                    if (userId == null)
                    {
                        // Session hết hạn hoặc chưa đăng nhập → redirect về login
                        var returnUrl = Uri.EscapeDataString(path);
                        context.Response.Redirect($"/Account/Login?returnUrl={returnUrl}");
                        return;
                    }
                }
            }

            await _next(context);
        }
    }
}
