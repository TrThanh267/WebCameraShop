// Controllers/AccountController.cs
using Assigmemt_Thanh_C4.Models.DataModels;
using AssigmentC4_TrinhHuuThanh.Data;
using AssigmentC4_TrinhHuuThanh.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BanMayAnh.Controllers
{
    public class AccountController : Controller
    {
        private readonly AssigmentThanhC4Context _context;
        private readonly IEmailService _emailService;

        public AccountController(AssigmentThanhC4Context context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ── LOGIN ──────────────────────────────────────────────────
        public IActionResult Login(string returnUrl = null)
        {
            if (HttpContext.Session.GetInt32("NguoiDungID") != null)
                return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string tenDangNhap, string matKhau, string returnUrl = null)
        {
            if (string.IsNullOrEmpty(tenDangNhap) || string.IsNullOrEmpty(matKhau))
            { TempData["Error"] = "Vui lòng nhập đầy đủ thông tin!"; return View(); }

            var nd = await _context.NguoiDungs.Include(n => n.Quyen)
                .FirstOrDefaultAsync(n => n.TenDangNhap == tenDangNhap);

            if (nd == null || !BCrypt.Net.BCrypt.Verify(matKhau, nd.MatKhau))
            { TempData["Error"] = "Tên đăng nhập hoặc mật khẩu không đúng!"; return View(); }

            HttpContext.Session.SetInt32("NguoiDungID", nd.NguoiDungID);
            HttpContext.Session.SetString("TenDangNhap", nd.TenDangNhap);
            HttpContext.Session.SetString("HoTen", nd.HoTen ?? nd.TenDangNhap);
            HttpContext.Session.SetString("Quyen", nd.Quyen?.TenQuyen ?? "Khách hàng");
            TempData["Success"] = $"Xin chào {nd.HoTen ?? nd.TenDangNhap}!";

            if (nd.Quyen?.TenQuyen == "Admin") return RedirectToAction("Index", "Admin");
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        // ── REGISTER ───────────────────────────────────────────────
        public IActionResult Register() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(NguoiDung nd, string xacNhanMatKhau)
        {
            if (string.IsNullOrEmpty(nd.TenDangNhap) || string.IsNullOrEmpty(nd.MatKhau))
            { TempData["Error"] = "Vui lòng nhập đầy đủ thông tin!"; return View(nd); }

            if (nd.MatKhau != xacNhanMatKhau)
            { TempData["Error"] = "Mật khẩu xác nhận không khớp!"; return View(nd); }

            if (nd.MatKhau.Length < 6)
            { TempData["Error"] = "Mật khẩu phải có ít nhất 6 ký tự!"; return View(nd); }

            // ── Kiểm tra tên đăng nhập ────────────────────────────────
            if (await _context.NguoiDungs.AnyAsync(n => n.TenDangNhap == nd.TenDangNhap))
            { TempData["Error"] = "Tên đăng nhập đã tồn tại!"; return View(nd); }

            // ── Kiểm tra Email đã tồn tại chưa ───────────────────────
            if (!string.IsNullOrWhiteSpace(nd.Email))
            {
                bool emailExist = await _context.NguoiDungs
                    .AnyAsync(n => n.Email != null &&
                                   n.Email.ToLower() == nd.Email.Trim().ToLower());
                if (emailExist)
                { TempData["Error"] = "Email này đã được dùng bởi tài khoản khác!"; return View(nd); }
            }

            // ── Kiểm tra SĐT đã tồn tại chưa ─────────────────────────
            if (!string.IsNullOrWhiteSpace(nd.SoDienThoai))
            {
                var sdt = nd.SoDienThoai.Trim().Replace("-", "").Replace(" ", "");
                bool sdtExist = await _context.NguoiDungs
                    .AnyAsync(n => n.SoDienThoai != null &&
                                   n.SoDienThoai.Replace("-", "").Replace(" ", "") == sdt);
                if (sdtExist)
                { TempData["Error"] = "Số điện thoại này đã được dùng bởi tài khoản khác!"; return View(nd); }

                nd.SoDienThoai = sdt; // lưu dạng chuẩn
            }

            // ── Lưu ──────────────────────────────────────────────────
            nd.MatKhau = BCrypt.Net.BCrypt.HashPassword(nd.MatKhau);
            nd.Email = nd.Email?.Trim().ToLower();
            nd.NgayTao = DateTime.Now;
            nd.QuyenID = 2;

            _context.Add(nd);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }

        // ── LOGOUT ─────────────────────────────────────────────────
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "Đăng xuất thành công!";
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied() => View();

        // ── THÔNG TIN CÁ NHÂN ─────────────────────────────────────
        public async Task<IActionResult> ThongTinCaNhan()
        {
            var userId = HttpContext.Session.GetInt32("NguoiDungID");
            if (userId == null) return RedirectToAction("Login", new { returnUrl = "/Account/ThongTinCaNhan" });

            var nd = await _context.NguoiDungs.Include(n => n.Quyen)
                .FirstOrDefaultAsync(n => n.NguoiDungID == userId);
            if (nd == null) return NotFound();

            ViewBag.DonHangs = await _context.DonHangs
                .Include(d => d.ChiTietDonHangs).ThenInclude(ct => ct.SanPham)
                .Where(d => d.NguoiDungID == userId)
                .OrderByDescending(d => d.NgayDat).Take(5).ToListAsync();

            return View(nd);
        }

        // ── OTP HELPERS ────────────────────────────────────────────
        private static string TaoOtp() => new Random().Next(100000, 999999).ToString();

        private void LuuOtp(string otp, string purpose, string? pending = null)
        {
            HttpContext.Session.SetString("Otp_Code", otp);
            HttpContext.Session.SetString("Otp_Purpose", purpose);
            HttpContext.Session.SetString("Otp_Expire", DateTime.Now.AddMinutes(5).ToString("o"));
            if (pending != null) HttpContext.Session.SetString("Otp_Pending", pending);
        }

        private (bool ok, string err) KiemTraOtp(string nhap, string purpose)
        {
            var code = HttpContext.Session.GetString("Otp_Code");
            var purp = HttpContext.Session.GetString("Otp_Purpose");
            var expStr = HttpContext.Session.GetString("Otp_Expire");
            if (code == null || purp != purpose)
                return (false, "Mã OTP không hợp lệ. Vui lòng yêu cầu lại.");
            if (DateTime.TryParse(expStr, out var exp) && DateTime.Now > exp)
                return (false, "Mã OTP đã hết hạn. Vui lòng yêu cầu lại.");
            if (nhap?.Trim() != code)
                return (false, "Mã OTP không đúng!");
            return (true, "");
        }

        private void XoaOtp()
        {
            HttpContext.Session.Remove("Otp_Code");
            HttpContext.Session.Remove("Otp_Purpose");
            HttpContext.Session.Remove("Otp_Expire");
            HttpContext.Session.Remove("Otp_Pending");
        }

        private static string MaskEmail(string email)
        {
            var p = email.Split('@');
            if (p.Length != 2) return email;
            var n = p[0];
            var m = n.Length <= 3 ? new string('*', n.Length) : n[..2] + new string('*', n.Length - 2);
            return $"{m}@{p[1]}";
        }

        // ── BƯỚC 1A: Gửi OTP cập nhật thông tin ──────────────────
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiOtpThongTin(string hoTen, string email,
    string soDienThoai, string diaChi)
        {
            var userId = HttpContext.Session.GetInt32("NguoiDungID");
            if (userId == null) return RedirectToAction("Login");

            var nd = await _context.NguoiDungs.FindAsync(userId);
            if (nd == null) return NotFound();

            // ── Kiểm tra Email trùng (bỏ qua chính mình) ─────────────
            if (!string.IsNullOrWhiteSpace(email))
            {
                var emailClean = email.Trim().ToLower();
                bool emailExist = await _context.NguoiDungs
                    .AnyAsync(n => n.NguoiDungID != userId &&
                                   n.Email != null &&
                                   n.Email.ToLower() == emailClean);
                if (emailExist)
                {
                    TempData["Error"] = "Email này đã được dùng bởi tài khoản khác!";
                    return RedirectToAction(nameof(ThongTinCaNhan));
                }
            }

            // ── Kiểm tra SĐT trùng (bỏ qua chính mình) ───────────────
            if (!string.IsNullOrWhiteSpace(soDienThoai))
            {
                var sdtClean = soDienThoai.Trim().Replace("-", "").Replace(" ", "");
                bool sdtExist = await _context.NguoiDungs
                    .AnyAsync(n => n.NguoiDungID != userId &&
                                   n.SoDienThoai != null &&
                                   n.SoDienThoai.Replace("-", "").Replace(" ", "") == sdtClean);
                if (sdtExist)
                {
                    TempData["Error"] = "Số điện thoại này đã được dùng bởi tài khoản khác!";
                    return RedirectToAction(nameof(ThongTinCaNhan));
                }
            }

            // ── Xác định email nhận OTP ───────────────────────────────
            var targetEmail = !string.IsNullOrWhiteSpace(email)
                ? email.Trim()
                : nd.Email;

            if (string.IsNullOrEmpty(targetEmail))
            {
                TempData["Error"] = "Vui lòng nhập email để nhận mã OTP!";
                return RedirectToAction(nameof(ThongTinCaNhan));
            }

            // ── Gửi OTP ───────────────────────────────────────────────
            var otp = TaoOtp();
            LuuOtp(otp, "cap-nhat-thong-tin",
                $"{hoTen}||{email?.Trim().ToLower()}||{soDienThoai?.Trim().Replace("-", "").Replace(" ", "")}||{diaChi}");

            try
            {
                await _emailService.SendOtpAsync(targetEmail, otp, "cap-nhat-thong-tin");
                TempData["InfoMsg"] = $"Mã OTP đã gửi đến {MaskEmail(targetEmail)}";
                return RedirectToAction(nameof(XacNhanOtp));
            }
            catch
            {
                TempData["Error"] = "Không thể gửi email. Kiểm tra cấu hình SMTP!";
                return RedirectToAction(nameof(ThongTinCaNhan));
            }
        } 

        // ── BƯỚC 1B: Gửi OTP đổi mật khẩu ───────────────────────
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> GuiOtpDoiMatKhau(string matKhauCu,
            string matKhauMoi, string xacNhanMatKhau)
        {
            var userId = HttpContext.Session.GetInt32("NguoiDungID");
            if (userId == null) return RedirectToAction("Login");

            var nd = await _context.NguoiDungs.FindAsync(userId);
            if (nd == null) return NotFound();

            if (!BCrypt.Net.BCrypt.Verify(matKhauCu, nd.MatKhau))
            { TempData["ErrorMatKhau"] = "Mật khẩu hiện tại không đúng!"; return RedirectToAction(nameof(ThongTinCaNhan)); }

            if (matKhauMoi != xacNhanMatKhau)
            { TempData["ErrorMatKhau"] = "Mật khẩu xác nhận không khớp!"; return RedirectToAction(nameof(ThongTinCaNhan)); }

            if (matKhauMoi.Length < 6)
            { TempData["ErrorMatKhau"] = "Mật khẩu mới phải có ít nhất 6 ký tự!"; return RedirectToAction(nameof(ThongTinCaNhan)); }

            if (string.IsNullOrEmpty(nd.Email))
            { TempData["ErrorMatKhau"] = "Tài khoản chưa có email. Cập nhật email trước!"; return RedirectToAction(nameof(ThongTinCaNhan)); }

            var otp = TaoOtp();
            LuuOtp(otp, "doi-mat-khau", BCrypt.Net.BCrypt.HashPassword(matKhauMoi));

            try
            {
                await _emailService.SendOtpAsync(nd.Email, otp, "doi-mat-khau");
                TempData["InfoMsg"] = $"Mã OTP đã gửi đến {MaskEmail(nd.Email)}";
                return RedirectToAction(nameof(XacNhanOtp));
            }
            catch
            {
                TempData["ErrorMatKhau"] = "Không thể gửi email. Kiểm tra cấu hình SMTP!";
                return RedirectToAction(nameof(ThongTinCaNhan));
            }
        }

        // ── BƯỚC 2: Trang nhập OTP ────────────────────────────────
        public IActionResult XacNhanOtp()
        {
            if (HttpContext.Session.GetString("Otp_Code") == null)
                return RedirectToAction(nameof(ThongTinCaNhan));
            return View();
        }

        // ── BƯỚC 3: Xác nhận OTP → thực thi thay đổi ────────────
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhanOtp(string otpNhap)
        {
            var userId = HttpContext.Session.GetInt32("NguoiDungID");
            if (userId == null) return RedirectToAction("Login");

            var purpose = HttpContext.Session.GetString("Otp_Purpose")!;
            var (ok, err) = KiemTraOtp(otpNhap, purpose);

            if (!ok) { TempData["OtpError"] = err; return View(); }

            var nd = await _context.NguoiDungs.FindAsync(userId);
            if (nd == null) return NotFound();

            if (purpose == "cap-nhat-thong-tin")
            {
                var parts = HttpContext.Session.GetString("Otp_Pending")?.Split("||");
                if (parts?.Length == 4)
                {
                    nd.HoTen = parts[0];
                    nd.Email = parts[1];
                    nd.SoDienThoai = parts[2];
                    nd.DiaChi = parts[3];
                    await _context.SaveChangesAsync();
                    HttpContext.Session.SetString("HoTen", nd.HoTen ?? nd.TenDangNhap);
                }
                XoaOtp();
                TempData["Success"] = "Cập nhật thông tin thành công!";
            }
            else if (purpose == "doi-mat-khau")
            {
                var hash = HttpContext.Session.GetString("Otp_Pending");
                if (!string.IsNullOrEmpty(hash))
                {
                    nd.MatKhau = hash;
                    await _context.SaveChangesAsync();
                }
                XoaOtp();
                TempData["SuccessMatKhau"] = "Đổi mật khẩu thành công!";
            }

            return RedirectToAction(nameof(ThongTinCaNhan));
        }

        // ── GỬI LẠI OTP ───────────────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> GuiLaiOtp()
        {
            var userId = HttpContext.Session.GetInt32("NguoiDungID");
            if (userId == null) return RedirectToAction("Login");

            var nd = await _context.NguoiDungs.FindAsync(userId);
            if (nd == null || string.IsNullOrEmpty(nd.Email))
            { TempData["OtpError"] = "Không tìm thấy email!"; return RedirectToAction(nameof(XacNhanOtp)); }

            var purpose = HttpContext.Session.GetString("Otp_Purpose") ?? "doi-mat-khau";
            var pending = HttpContext.Session.GetString("Otp_Pending");
            var otp = TaoOtp();
            LuuOtp(otp, purpose, pending);

            try
            {
                await _emailService.SendOtpAsync(nd.Email, otp, purpose);
                TempData["InfoMsg"] = $"Đã gửi lại OTP đến {MaskEmail(nd.Email)}";
            }
            catch { TempData["OtpError"] = "Không thể gửi email!"; }

            return RedirectToAction(nameof(XacNhanOtp));
        }

        // ── TẠO ADMIN TẠM (xóa sau khi dùng) ─────────────────────
        public async Task<IActionResult> TaoAdmin()
        {
            if (await _context.NguoiDungs.AnyAsync(n => n.TenDangNhap == "admin"))
                return Content("Admin đã tồn tại!");
            _context.NguoiDungs.Add(new NguoiDung
            {
                TenDangNhap = "admin",
                MatKhau = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                HoTen = "Quản trị viên",
                Email = "admin@camerashop.vn",
                NgayTao = DateTime.Now,
                QuyenID = 1
            });
            await _context.SaveChangesAsync();
            return Content("✅ admin / Admin@123 — HÃY XÓA ACTION NÀY!");
        }
        // ── Quen mat khau ─────────────────────
        public IActionResult QuenMatKhau() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> QuenMatKhau(string tenDangNhapOrEmail)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhapOrEmail))
            {
                TempData["QMKError"] = "Vui lòng nhập tên đăng nhập hoặc email!";
                return View();
            }

            // Tìm user theo tên đăng nhập HOẶC email
            var nd = await _context.NguoiDungs
                .FirstOrDefaultAsync(n =>
                    n.TenDangNhap == tenDangNhapOrEmail.Trim() ||
                    (n.Email != null && n.Email.ToLower() == tenDangNhapOrEmail.Trim().ToLower()));

            // Luôn báo thành công dù tìm thấy hay không (tránh lộ thông tin)
            if (nd == null || string.IsNullOrEmpty(nd.Email))
            {
                TempData["QMKInfo"] = "Nếu tài khoản tồn tại và có email, mã OTP đã được gửi.";
                return View();
            }

            var otp = TaoOtp();
            // Lưu userId vào session để dùng ở bước đặt lại mật khẩu
            HttpContext.Session.SetString("Otp_Code", otp);
            HttpContext.Session.SetString("Otp_Purpose", "quen-mat-khau");
            HttpContext.Session.SetString("Otp_Expire", DateTime.Now.AddMinutes(5).ToString("o"));
            HttpContext.Session.SetString("Otp_Pending", nd.NguoiDungID.ToString()); // lưu userId

            try
            {
                await _emailService.SendOtpAsync(nd.Email, otp, "quen-mat-khau");
                TempData["InfoMsg"] = $"Mã OTP đã gửi đến {MaskEmail(nd.Email)}";
                TempData["OtpPurpose"] = "quen-mat-khau";
                return RedirectToAction(nameof(XacNhanOtpQuenMK));
            }
            catch
            {
                TempData["QMKError"] = "Không thể gửi email. Vui lòng thử lại sau!";
                return View();
            }
        }

        public IActionResult XacNhanOtpQuenMK()
        {
            if (HttpContext.Session.GetString("Otp_Code") == null ||
                HttpContext.Session.GetString("Otp_Purpose") != "quen-mat-khau")
                return RedirectToAction(nameof(QuenMatKhau));

            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhanOtpQuenMK(string otpNhap,
    string matKhauMoi, string xacNhanMatKhau)
        {
            var (ok, err) = KiemTraOtp(otpNhap, "quen-mat-khau");
            if (!ok) { TempData["OtpError"] = err; return View(); }

            if (matKhauMoi != xacNhanMatKhau)
            { TempData["OtpError"] = "Mật khẩu xác nhận không khớp!"; return View(); }

            if (matKhauMoi.Length < 6)
            { TempData["OtpError"] = "Mật khẩu mới phải có ít nhất 6 ký tự!"; return View(); }

            var userIdStr = HttpContext.Session.GetString("Otp_Pending");
            if (!int.TryParse(userIdStr, out int userId))
            { TempData["OtpError"] = "Phiên làm việc hết hạn. Vui lòng thử lại!"; return View(); }

            var nd = await _context.NguoiDungs.FindAsync(userId);
            if (nd == null) return NotFound();

            nd.MatKhau = BCrypt.Net.BCrypt.HashPassword(matKhauMoi);
            await _context.SaveChangesAsync();
            XoaOtp();

            TempData["Success"] = "Đặt lại mật khẩu thành công! Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }

        [HttpPost]
        public async Task<IActionResult> GuiLaiOtpQuenMK(string tenDangNhapOrEmail)
        {
            var nd = await _context.NguoiDungs
                .FirstOrDefaultAsync(n =>
                    n.TenDangNhap == tenDangNhapOrEmail ||
                    (n.Email != null && n.Email.ToLower() == tenDangNhapOrEmail.ToLower()));

            if (nd == null || string.IsNullOrEmpty(nd.Email))
            { TempData["OtpError"] = "Không tìm thấy tài khoản!"; return RedirectToAction(nameof(XacNhanOtpQuenMK)); }

            var otp = TaoOtp();
            HttpContext.Session.SetString("Otp_Code", otp);
            HttpContext.Session.SetString("Otp_Purpose", "quen-mat-khau");
            HttpContext.Session.SetString("Otp_Expire", DateTime.Now.AddMinutes(5).ToString("o"));
            HttpContext.Session.SetString("Otp_Pending", nd.NguoiDungID.ToString());

            try
            {
                await _emailService.SendOtpAsync(nd.Email, otp, "quen-mat-khau");
                TempData["InfoMsg"] = $"Đã gửi lại OTP đến {MaskEmail(nd.Email)}";
            }
            catch { TempData["OtpError"] = "Không thể gửi email!"; }

            return RedirectToAction(nameof(XacNhanOtpQuenMK));
        }
    }
}