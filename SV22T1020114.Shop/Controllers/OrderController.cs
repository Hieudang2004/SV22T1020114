using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020114.BusinessLayers;
using SV22T1020114.Models.Sales;

namespace SV22T1020114.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        public async Task<IActionResult> Index()
        {
            try
            {
                var user = User.GetUserData();
                if (user == null) return RedirectToAction("Login", "Account");

                var input = new SV22T1020114.Models.Sales.OrderSearchInput()
                {
                    Page = 1,
                    PageSize = 20,
                    SearchValue = user.DisplayName ?? string.Empty
                };

                var result = await SalesDataService.ListOrdersAsync(input);
                return View(result);
            }
            catch (Exception ex)
            {
                return View("Error", new List<Order>());
            }
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(string province = "", string address = "")
        {
            var user = User.GetUserData();
            if (user == null) return RedirectToAction("Login", "Account");

            var cart = ShoppingCartService.GetShoppingCart();
            if (cart == null || cart.Count == 0)
                return RedirectToAction("Index", "Cart");
            try
            {
                var order = new Order()
                {
                    CustomerID = int.TryParse(user.UserId, out var cid) ? cid : 0,
                    DeliveryProvince = province,
                    DeliveryAddress = address,
                    Status = SV22T1020114.Models.Sales.OrderStatusEnum.New,
                    OrderTime = DateTime.Now
                };

                int orderId = await SalesDataService.AddOrderAsync(order);
                if (orderId > 0)
                {
                    foreach (var item in cart)
                    {
                        var detail = new OrderDetail()
                        {
                            OrderID = orderId,
                            ProductID = item.ProductID,
                            Quantity = item.Quantity,
                            SalePrice = item.SalePrice
                        };
                        await SalesDataService.AddDetailAsync(detail);
                    }

                    ShoppingCartService.ClearCart();
                    return RedirectToAction("Detail", new { id = orderId });
                }

                return RedirectToAction("Index", "Cart");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tạo đơn hàng: " + ex.Message;
                return RedirectToAction("Index", "Cart");
            }
        }

        public async Task<IActionResult> Detail(int id)
        {
            try
            {
                var order = await SalesDataService.GetOrderAsync(id);
                if (order == null) return NotFound();

                var details = await SalesDataService.ListDetailsAsync(id);
                ViewBag.Details = details;
                return View(order);
            }
            catch (Exception ex)
            {
                return RedirectToAction("Index");
            }
        }
    }
}

