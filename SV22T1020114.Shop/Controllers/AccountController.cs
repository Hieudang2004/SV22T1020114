using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SV22T1020114.BusinessLayers;
using SV22T1020114.Models.Partner;


namespace SV22T1020114.Shop.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password, string returnUrl = null)
        {
            ViewBag.Username = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Vui lòng nhập email và mật khẩu.");
                return View();
            }
            try
            {
                string hashed = CryptHelper.HashMD5(password);
                var user = await SecurityDataService.AuthenticateCustomerAsync(username, hashed);

                if (user == null)
                {
                    ModelState.AddModelError("", "Nhập sai email hoặc mật khẩu");
                    return View();
                }


                var userData = new WebUserData()
                {
                    UserId = user.UserId.ToString(),
                    UserName = user.UserName,
                    DisplayName = user.DisplayName,
                    Email = user.UserName,
                    Roles = user.RoleNames?.Split(',', ';').ToList() ?? new List<string>()
                };

                var principal = userData.CreatePrincipal();

                await HttpContext.SignInAsync("CustomerCookie", principal);

                var displayName = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName : user.DisplayName;
                HttpContext.Session.SetString("CustomerName", displayName);

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận. Vui lòng thử lại sau.");
                return View();
            }
        }
        [HttpPost]
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Register(string customerName, string email, string password)
        {
            if (string.IsNullOrWhiteSpace(customerName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin.");
                return View();
            }
            try
            {
                bool isValid = await PartnerDataService.ValidatelCustomerEmailAsync(email);
                if (!isValid)
                {
                    ModelState.AddModelError("", "Email đã tồn tại.");
                    return View();
                }
                string hashed = CryptHelper.HashMD5(password);

                var customer = new SV22T1020114.Models.Partner.Customer()
                {
                    CustomerName = customerName,
                    Email = email,
                    Password = hashed
                };

                await PartnerDataService.AddCustomerAsync(customer);
                var repo = new SV22T1020114.DataLayers.SQLServer.CustomerAccountRepository(
                    ApplicationContext.Configuration?.GetConnectionString("LiteCommerceDB")
                    ?? SV22T1020114.BusinessLayers.Configuration.ConnectionString
                );

                var user = await repo.AuthenticateAsync(email, hashed);

                var userData = new WebUserData()
                {
                    UserId = user.UserId.ToString(),
                    UserName = user.UserName,
                    DisplayName = user.DisplayName,
                    Email = user.UserName,
                    Roles = new List<string> { "Customer" }
                };

                var principal = userData.CreatePrincipal();
                await HttpContext.SignInAsync("CustomerCookie", principal);

                var displayNameReg = string.IsNullOrWhiteSpace(user.DisplayName) ? user.UserName : user.DisplayName;
                HttpContext.Session.SetString("CustomerName", displayNameReg);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận. Vui lòng thử lại sau.");
                return View();
            }
        }


        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = User.GetUserData();
            if (user == null) return RedirectToAction("Login");

            int id = int.Parse(user.UserId);
            var customer = await PartnerDataService.GetCustomerAsync(id);

            return View(customer);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Profile(SV22T1020114.Models.Partner.Customer model)
        {
            await PartnerDataService.UpdateCustomerAsync(model);

            var nameToShow = string.IsNullOrWhiteSpace(model.CustomerName) ? model.Email : model.CustomerName;
            HttpContext.Session.SetString("CustomerName", nameToShow);

            ViewBag.Message = "Cập nhật thành công";
            return View(model);
        }

        [Authorize]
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

                var user = await SecurityDataService.AuthenticateCustomerAsync(userName, oldPassword);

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
                ViewBag.Error = "Hệ thống tạm thời đang bận. Vui lòng thử lại sau.";
                return View();
            }

        }


        public IActionResult AccessDenied()
        {
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync("CustomerCookie");
            return RedirectToAction("Login");
        }
    }
}
