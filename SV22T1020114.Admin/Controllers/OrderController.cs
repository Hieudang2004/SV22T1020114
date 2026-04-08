using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020114.Admin;
using SV22T1020114.BusinessLayers;
using SV22T1020114.Models.Catalog;
using SV22T1020114.Models.Common;
using SV22T1020114.Models.Sales;


namespace SV22T1020114.Admin.Controllers
{
    /// <summary>
    /// Quản lý đơn hàng trong hệ thống
    /// </summary>
    //[Authorize(Roles = $"{WebUserRoles.Sales},{WebUserRoles.Administrator}")]
    //[Authorize(Roles = "employee,admin")]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "OrderSearchInput";
        private const string PRODUCT_SEARCH = "SearchProductToSale";
        /// <summary>
        /// Hiển thị danh sách đơn hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult Index()
        {
            try
            {
                var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
                if (input == null)
                    input = new OrderSearchInput()
                    {
                        Page = 1,
                        PageSize = ApplicationContext.PageSize,
                        SearchValue = "",
                        DateFrom = null,
                        DateTo = null
                    };
                return View(input);
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View(new OrderSearchInput() { Page = 1, PageSize = ApplicationContext.PageSize });
            }
        }

        /// <summary>
        /// Tìm kiếm đơn hàng theo điều kiện
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            try
            {
                await Task.Delay(100);
                // Defensive: sometimes client URL is malformed and model binder doesn't set Status.
                if ((int)input.Status == 0)
                {
                    var raw = Request.QueryString.Value ?? "";
                    var m = System.Text.RegularExpressions.Regex.Match(raw, "[?&]Status=([\\-0-9]+)");
                    if (m.Success && int.TryParse(m.Groups[1].Value, out int s))
                        input.Status = (OrderStatusEnum)s;
                }

                var result = await SalesDataService.ListOrdersAsync(input);
                ApplicationContext.SetSessionData(ORDER_SEARCH, input);
                return View("SearchResult", result);
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("SearchResult", new List<OrderViewInfo>());
            }
        }

        /// <summary>
        /// AJAX partial for search results
        /// </summary>
        public async Task<IActionResult> SearchResult(OrderSearchInput input)
        {
            try { 
            await Task.Delay(50);
            if ((int)input.Status == 0)
            {
                var raw = Request.QueryString.Value ?? "";
                var m = System.Text.RegularExpressions.Regex.Match(raw, "[?&]Status=([\\-0-9]+)");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int s))
                    input.Status = (OrderStatusEnum)s;
            }

            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            return PartialView("SearchResult", result);
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return PartialView("SearchResult", new List<OrderViewInfo>());
            }
        }

        private OrderSearchInput NormalizeOrderSearchInput(OrderSearchInput input)
        {
            try { 
            if (input == null) input = new OrderSearchInput();

            // Try parse query string values if present (defensive)
            var q = Request.Query;
            if (q.ContainsKey("Status"))
            {
                if (int.TryParse(q["Status"].ToString(), out int s))
                {
                    // allow 0 as all
                    input.Status = (SV22T1020114.Models.Sales.OrderStatusEnum)s;
                }
            }
            // dates
            if (q.ContainsKey("DateFrom"))
            {
                if (DateTime.TryParse(q["DateFrom"].ToString(), out var df)) input.DateFrom = df;
                else input.DateFrom = null;
            }
            if (q.ContainsKey("DateTo"))
            {
                if (DateTime.TryParse(q["DateTo"].ToString(), out var dt)) input.DateTo = dt;
                else input.DateTo = null;
            }

            // page/pageSize handled by model binder usually
            return input;
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return new OrderSearchInput() { Page = 1, PageSize = ApplicationContext.PageSize };
            }
        }

        /// <summary>
        /// Tìm kiếm bên trái
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            try { 
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View(new PagedResult<Product>());
            }
        }

        /// <summary>
        /// Tạo mới đơn hàng
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            try
            {
                var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
                if (input == null)
                {
                    input = new ProductSearchInput()
                    {
                        Page = 1,
                        PageSize = 3,
                        SearchValue = ""
                    };
                }
                return View(input);
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View(new ProductSearchInput() { Page = 1, PageSize = 3 });
            }
        }

        public IActionResult ShowCart()
        {
            try { 
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View(new List<OrderDetailViewInfo>());
            }
        }
        /// <summary>
        /// Thêm một mặt hàng vào giỏ hàng để tạo đơn hàng mới hoặc cập nhật đơn hàng đang xử lý
        /// </summary>
        /// <param name="productId"></param>
        /// <returns></returns>
        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal price)
        {
            try
            {
                if (quantity <= 0)
                    return Json(new ApiResult(0, "Số lượng không hợp lệ"));
                if (price < 0)
                    return Json(new ApiResult(0, "Giá bán không hợp lệ"));

                var product = await CatalogDataService.GetProductAsync(productID);
                if (product == null)
                    return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
                if (!product.IsSelling)
                    return Json(new ApiResult(0, "Mặt hàng đã ngừng kinh doanh"));

                ShoppingCartService.AddCartItem(new OrderDetailViewInfo()
                {
                    ProductID = productID,
                    ProductName = product.ProductName,
                    Quantity = quantity,
                    SalePrice = price,
                    Unit = product.Unit,
                    Photo = product.Photo ?? "nophoto.png"
                });
                return Json(new ApiResult(1, "Thêm mặt hàng vào giỏ thành công"));
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return Json(new ApiResult(0, "Hệ thống tạm thời đang bận, vui lòng thử lại sau"));
            }
        }
        /// <summary>
        /// Lưu đơn hàng mới từ dữ liệu nhập và danh sách mặt hàng trong giỏ.
        /// Thực hiện:
        /// - Kiểm tra giỏ hàng có dữ liệu hay không
        /// - Tạo đơn hàng mới (Order)
        /// - Thêm từng mặt hàng vào chi tiết đơn hàng (OrderDetail)
        /// - Xóa giỏ hàng sau khi lưu thành công
        /// </summary>
        /// <param name="data">Thông tin đơn hàng (khách hàng, địa chỉ giao hàng,...)</param>
        /// <returns>
        /// Nếu thành công: chuyển đến trang chi tiết đơn hàng vừa tạo.
        /// Nếu thất bại: quay lại trang tạo đơn hàng và hiển thị lỗi.
        /// </returns>
        [HttpPost]
        public async Task<IActionResult> UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            try { 
            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1, "Cập nhật mặt hàng trong giỏ thành công"));
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return Json(new ApiResult(0, "Hệ thống tạm thời đang bận, vui lòng thử lại sau"));
            }
        }
        /// <summary>
        /// Hiển thị chi tiết đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xem chi tiết</param>
        /// <returns></returns>

        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Detail(int id = 0)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);

            ViewBag.Details = details;
            return View(order);
        }


        [HttpGet]
        [HttpPost]

        public async Task<IActionResult> DeleteOrderDetail(int orderID, int productID)
        {
            if (Request.Method == "POST")
            {
                var order = await SalesDataService.GetOrderAsync(orderID);
                if (order == null)
                    return Json(new ApiResult(0, "Đơn hàng không tồn tại"));

                if (!await SalesDataService.CanModifyOrderAsync(orderID))
                    return Json(new ApiResult(0, "Không được phép xóa mặt hàng khi đơn hàng không ở trạng thái Chờ duyệt"));

                bool result = await SalesDataService.DeleteDetailAsync(orderID, productID);
                if (result) return Json(new ApiResult(1, "Xóa mặt hàng thành công"));
                return Json(new ApiResult(0, "Xóa thất bại"));
            }

            ViewBag.OrderID = orderID;
            ViewBag.ProductID = productID;
            ViewBag.CanModify = await SalesDataService.CanModifyOrderAsync(orderID);
            return PartialView("DeleteOrderDetail");
        }

        [HttpGet]
        public async Task<IActionResult> EditOrderDetail(int orderID, int productID)
        {
            var detail = await SalesDataService.GetDetailAsync(orderID, productID);
            if (detail == null)
                return NotFound();
            ViewBag.CanModify = await SalesDataService.CanModifyOrderAsync(orderID);
            return PartialView("EditOrderDetail", detail);
        }

        [HttpPost]
        public async Task<IActionResult> EditOrderDetail(OrderDetail data)
        {
            if (data == null)
                return Json(new ApiResult(0, "Dữ liệu không hợp lệ"));

            var order = await SalesDataService.GetOrderAsync(data.OrderID);
            if (order == null)
                return Json(new ApiResult(0, "Đơn hàng không tồn tại"));

            if (!await SalesDataService.CanModifyOrderAsync(data.OrderID))
                return Json(new ApiResult(0, "Không được phép chỉnh sửa mặt hàng khi đơn hàng không ở trạng thái Chờ duyệt"));

            var ok = await SalesDataService.UpdateDetailAsync(data);
            if (ok) return Json(new ApiResult(1, "Cập nhật mặt hàng thành công"));
            return Json(new ApiResult(0, "Không thể cập nhật mặt hàng"));
        }

        [HttpGet]

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            try
            {
                var cart = ShoppingCartService.GetShoppingCart();
                if (cart.Count == 0)
                    return Json(new ApiResult(0, "Giỏ hàng trống. Không lập được đơn hàng"));

                var order = new Order()
                {
                    CustomerID = customerID == 0 ? null : customerID,
                    DeliveryAddress = address,
                    DeliveryProvince = province,
                };

                int oderID = await SalesDataService.AddOrderAsync(order);
                foreach (var item in cart)
                {
                    item.OrderID = oderID;
                    await SalesDataService.AddDetailAsync(item);
                }
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(oderID));
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return Json(new ApiResult(0, "Hệ thống tạm thời đang bận, vui lòng thử lại sau"));
            }
        }
        /// <summary>
        /// Cập nhật thông tin (số lượng, giá bán) của một mặt hàng
        /// trong giỏ hàng hoặc một đơn hàng
        /// </summary>
        /// <param name="id">0: Giỏ hàng, Khác 0: Mã đơn hàng cần xử lý</param>
        /// <param name="productId">Mã hàng</param>
        /// <returns></returns>
        [HttpGet]
        [HttpPost]
        public IActionResult EditCartItem(int id = 0, int productID = 0)
        {

            var item = ShoppingCartService.GetCartItem(productID);
            return PartialView(item);
        }


        /// <summary>
        /// Xóa mặt hàng ra khỏi giỏ hoặc đơn hàng
        /// </summary>
        /// <param name="id">0: Cập nhật giỏ hàng, Khác 0: Cập nhật đơn hàng</param>
        /// <param name="productId">Mã hàng</param>
        /// <returns></returns>
        [HttpGet]
        [HttpPost]
        public IActionResult DeleteCartItem(int productID)
        {

            var item = ShoppingCartService.GetShoppingCart();
            ViewBag.ProductID = productID;
            if (Request.Method == "POST")
            {
                ShoppingCartService.RemoveCartItem(productID);
                return Json(new ApiResult(1, "Xóa mặt hàng khỏi giỏ thành công"));
            }
            return PartialView(item);
        }

        /// <summary>
        /// Xóa toàn giỏ hàng
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        [HttpPost]
        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1, "Xóa giỏ hàng thành công"));
            }
            return PartialView();
        }

        /// <summary>
        /// Hiển thị form xác nhận duyệt đơn hàng (modal)
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xác nhận</param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult AcceptModal(int id)
        {
            return PartialView("Accept", id);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            try
            {
                var userData = User.GetUserData();
                if (userData == null || !int.TryParse(userData.UserId, out int employeeID))
                    return Json(new ApiResult(0, "Người dùng chưa đăng nhập hoặc không có quyền"));

                var ok = await SalesDataService.AcceptOrderAsync(id, employeeID);
                if (ok) return Json(new ApiResult(1, "Duyệt đơn hàng thành công"));
                return Json(new ApiResult(0, "Không thể duyệt đơn hàng. Trạng thái không hợp lệ hoặc đơn hàng không tồn tại."));
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return Json(new ApiResult(0, "Hệ thống tạm thời đang bận, vui lòng thử lại sau"));
            }
        }
        /// <summary>
        /// Chuyển trạng đơn hàng cho người giao hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult ShippingModal(int id)
        {
            return PartialView("Shipping", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Shipping(int id, int shipperID = 1)
        {
            try { 
            var a = await SalesDataService.ShipOrderAsync(id, shipperID);
            if (a) return Json(new ApiResult(1, "Chuyển giao cho người giao hàng thành công"));
            return Json(new ApiResult(0, "Không thể chuyển đơn hàng. Trạng thái có thể không hợp lệ."));
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return Json(new ApiResult(0, "Hệ thống tạm thời đang bận, vui lòng thử lại sau"));
            }
        }

        /// <summary>
        /// Ghi nhận đơn hàng kết thúc thành công
        /// </summary>
        /// <param name="id">Mã đơn hàng </param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult FinishModal(int id)
        {
            return PartialView("Finish", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Finish(int id)
        {
            var ok = await SalesDataService.CompleteOrderAsync(id);
            if (ok) return Json(new ApiResult(1, "Đã đánh dấu hoàn tất đơn hàng"));
            return Json(new ApiResult(0, "Không thể hoàn tất đơn hàng. Trạng thái không hợp lệ."));
        }

        /// <summary>
        /// Từ chối đơn hàng(không duyệt)
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult RejectModal(int id)
        {
            return PartialView("Reject", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            try { 
            var userData = User.GetUserData();
            if (userData == null || !int.TryParse(userData.UserId, out int employeeID))
                return Json(new ApiResult(0, "Người dùng chưa đăng nhập hoặc không có quyền"));

            var ok = await SalesDataService.RejectOrderAsync(id, employeeID);
            if (ok) return Json(new ApiResult(1, "Đã từ chối đơn hàng"));
            return Json(new ApiResult(0, "Không thể từ chối đơn hàng. Trạng thái không hợp lệ."));
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return Json(new ApiResult(0, "Hệ thống tạm thời đang bận, vui lòng thử lại sau"));
            }
        }

        /// <summary>
        /// Hủy đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xủ lý</param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult CancelModal(int id)
        {
            return PartialView("Cancel", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var ok = await SalesDataService.CancelOrderAsync(id);
            if (ok) return Json(new ApiResult(1, "Đã hủy đơn hàng"));
            return Json(new ApiResult(0, "Không thể hủy đơn hàng. Trạng thái không hợp lệ."));
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xử lý</param>
        /// <returns></returns>
        [HttpGet]
        public IActionResult DeleteModal(int id)
        {
            return PartialView("Delete", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var ok = await SalesDataService.DeleteOrderAsync(id);
                if (ok) return Json(new ApiResult(1, "Đã xóa đơn hàng"));
                return Json(new ApiResult(0, "Không thể xóa đơn hàng."));
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                return Json(new ApiResult(0, "Hệ thống tạm thời đang bận, vui lòng thử lại sau"));
            }
        }
    }
}

