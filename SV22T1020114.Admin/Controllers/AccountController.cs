using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020114.BusinessLayers;
using SV22T1020114.Models.Security;

namespace SV22T1020114.Admin.Controllers
{
    /// <summary>
    /// Các chức năng liên quan đến tài khoản
    /// </summary>
    [Authorize]
    public class AccountController : Controller
    {
        ///<summary>
        /// Đăng nhập vào hệ thống
        ///</summary>
        ///<returns></returns>
        [HttpGet]
        [AllowAnonymous] //cho phép truy cập vào chức năng này mà không cần đăng nhập
        public IActionResult Login()
        {
            //User.GetUserData();
            return View();
        }
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            try
            {
                ViewBag.Username = username;

                if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                {
                    ModelState.AddModelError("Error", "Nhap ten va mat khau");
                    return View();
                }

                string hashedPassword = CryptHelper.HashMD5(password); //mã hóa mật khẩu trước khi so sánh với dữ liệu trong cơ sở dữ liệu, ví dụ:


                var userAccount = await SecurityDataService.AuthenticateEmployeeAsync(username, hashedPassword);


                if (userAccount == null)
                {
                    ModelState.AddModelError("Error", "Đăng nhập thất bại");
                    return View();
                }
                //Thông tin đăng nhập hợp lệ

                //Chuẩn bị thông tin ghi lên "giấy chứng nhận"
                var userData = new WebUserData()
                {
                    UserId = userAccount.UserId,
                    UserName = userAccount.UserName,
                    DisplayName = userAccount.DisplayName,
                    Email = userAccount.Email,
                    Photo = userAccount.Photo,
                    Roles = userAccount.RoleNames.Split(',').ToList() //chuyen chuoi "admin,datamanager" thanh List<string> ["admin", "datamanager"]
                };

                //Tạo ra "giấy chứng nhận" (ClaimPrincipal)
                var principal = userData.CreatePrincipal();

                //Trao giấy chứng nhận cho phía client (người dùng (đăng nhập))
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                return RedirectToAction("Index", "Home"); //Điều hướng về trang chủ sau khi đăng nhập thành công
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View();
            }
        }
        ///<summary>
        ///Đăng xuất khỏi hệ thống
        ///</summary>
        ///<returns></returns>
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear(); //xóa session trước khi đăng xuất
            await HttpContext.SignOutAsync();

            // sau này sẽ clear session
            return RedirectToAction("Login");
        }
        ///<summary>
        ///Thay đổi mật khẩu của người dùng
        ///</summary>
        ///<returns></returns>
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            try
            {
                var users = User.GetUserData();
                if (users == null)
                    return RedirectToAction("Login");

                if (string.IsNullOrWhiteSpace(oldPassword) ||
                    string.IsNullOrWhiteSpace(newPassword) ||
                    string.IsNullOrWhiteSpace(confirmPassword))
                {
                    ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin.");
                    return View();
                }
                //var userName = User.Identity.Name;
                var userName = users.UserName;

                if (newPassword != confirmPassword)
                {
                    ViewBag.Error = "Mật khẩu xác nhận không đúng";
                    return View();
                }

                oldPassword = CryptHelper.HashMD5(oldPassword);
                newPassword = CryptHelper.HashMD5(newPassword);

                var user = await SecurityDataService.AuthenticateEmployeeAsync(userName, oldPassword);

                if (user == null)
                {
                    ViewBag.Error = "Mật khẩu cũ không đúng";
                    return View();
                }

                await SecurityDataService.ChangeEmployeePasswordAsync(userName, newPassword);

                ViewBag.Success = "Đổi mật khẩu thành công";
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Hệ thống tạm thời đang bận, vui lòng thử lại sau";
                return View();
            }

        }



        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
