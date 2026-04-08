using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020114.Admin;
using SV22T1020114.BusinessLayers;
using SV22T1020114.Models.Catalog;
using SV22T1020114.Models.Common;
using SV22T1020114.Models.Partner;

namespace SV22T1020114.Admin.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";
        /// <summary>
        /// Hiển thị danh sách mặt hàng
        /// </summary>
        /// <returns>Trả về View chứa danh sách các mặt hàng</returns>
        public async Task<IActionResult> Index()
        {
            try
            {
                var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
                if (input == null)
                    input = new ProductSearchInput()
                    {
                        Page = 1,
                        PageSize = ApplicationContext.PageSize,
                        SearchValue = "",
                        CategoryID = 0,
                        SupplierID = 0,
                        MinPrice = 0,
                        MaxPrice = 0
                    };
                //ViewBag.Categories = await SelectListHelper.Categories();
                //ViewBag.Suppliers = await SelectListHelper.Suppliers();

                return View(input);
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View();
            }
        }
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            try
            {
                if (input.PageSize <= 0)
                    input.PageSize = ApplicationContext.PageSize;

                if (input.Page <= 0)
                    input.Page = 1;
                var result = await CatalogDataService.ListProductsAsync(input);
                ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
                return View(result);
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View();
            }
        }

        /// <summary>
        /// Hiển thị trang tạo mới mặt hàng
        /// </summary>
        /// <returns>Trả về View nhập thông tin mặt hàng mới</returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";
            var model = new Product()
            {
                ProductID = 0
            };
            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị trang cập nhật thông tin mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần chỉnh sửa</param>
        /// <returns>Trả về View cập nhật thông tin mặt hàng</returns>
        public async Task<IActionResult> Edit(int id, string name)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin mặt hàng";
                var model = await CatalogDataService.GetProductAsync(id);
                if (model == null)
                    return RedirectToAction("Index");
                ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
                ViewBag.ProductID = id;
                return View(model);
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("Edit", id);
            }
        }
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.ProductID == 0 ? "Bổ sung mặt hàng" : "Cập nhật thông tin mặt hàng";

                //Kiểm tra dữ liệu đầu vào có hợp lệ không

                //Sử dụng ModelState để lưu trữ các tình huống (thông báo) lỗi và gửi thông báo lỗi cho View
                //Giả thiết: chỉ cần nhập tên, email và tỉnh thành 

                if (string.IsNullOrWhiteSpace(data.ProductName))
                    ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");

                if (data.CategoryID <= 0)
                    ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

                if (data.SupplierID <= 0)
                    ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

                if (string.IsNullOrWhiteSpace(data.Unit))
                    ModelState.AddModelError(nameof(data.Unit), "*");

                if (data.Price <= 0)
                    ModelState.AddModelError(nameof(data.Price), "Vui lòng nhập giá của mặt hàng");

                if (!ModelState.IsValid)
                    //Nếu có lỗi, trả về View Edit để hiển thị lỗi
                    return View("Edit", data);

                //Xử lý upload ảnh
                if (uploadPhoto != null && uploadPhoto.Length > 0)
                {
                    //Xóa ảnh cũ nếu có
                    if (!string.IsNullOrEmpty(data.Photo))
                    {
                        string oldPath = Path.Combine(
                            Directory.GetCurrentDirectory(),
                            "wwwroot/images/products",
                            data.Photo
                        );

                        if (System.IO.File.Exists(oldPath))
                            System.IO.File.Delete(oldPath);
                    }
                    // Tạo tên file mới
                    string fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";

                    // Đường dẫn lưu
                    string folder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/products");

                    // Tạo folder nếu chưa có
                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    string filePath = Path.Combine(folder, fileName);

                    // Lưu file
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    // Gán vào model
                    data.Photo = fileName;
                }

                //(Tùy chọn) Hiệu chỉnh dữ liệu theo quy tắc của phần mềm


                //Luu vao CSDL
                if (data.ProductID == 0)
                    await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }
        /// <summary>
        /// Hiển thị trang xác nhận xóa mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xóa</param>
        /// <returns>Trả về View xác nhận xóa mặt hàng</returns>
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (Request.Method == "POST")
                {

                    await CatalogDataService.DeleteProductAsync(id);
                    return RedirectToAction("Index");

                }
                var model = await CatalogDataService.GetProductAsync(id);
                if (model == null)
                    return RedirectToAction("Index");
                ViewBag.CanDelete = !await CatalogDataService.IsUsedProductAsync(id);
                return View(model);
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("Edit", id);
            }
        }

        /// <summary>
        /// Hiển thị danh sách thuộc tính của một mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xem danh sách thuộc tính</param>
        /// <returns>Trả về View hiển thị danh sách thuộc tính của mặt hàng</returns>
        public async Task<IActionResult> ListAttributes(int id)
        {
            try { 
            ViewBag.ProductID = id;
            var data = await CatalogDataService.ListAttributesAsync(id);
            //return View(data);
            return PartialView(data);
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View();
            }
        }

        /// <summary>
        /// Hiển thị trang thêm mới thuộc tính cho mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần thêm thuộc tính</param>
        /// <returns>Trả về View nhập thông tin thuộc tính mới</returns>
        public IActionResult CreateAttribute(int id)
        {
            var model = new ProductAttribute()
            {
                AttributeID = 0,
                ProductID = id,
                DisplayOrder = 1
            };
            return View("EditAttribute", model);
            //return View();
        }

        /// <summary>
        /// Hiển thị trang cập nhật thuộc tính của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng chứa thuộc tính cần sửa</param>
        /// <param name="attributeId">Mã thuộc tính cần chỉnh sửa</param>
        /// <returns>Trả về View cập nhật thông tin thuộc tính</returns>
        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            try { 
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null)
                return RedirectToAction("Edit", new { id });

            return View("EditAttribute", model);
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return RedirectToAction("Edit", new { id });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(data.AttributeName))
                    ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên");

                if (string.IsNullOrWhiteSpace(data.AttributeValue))
                    ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị");

                if (!ModelState.IsValid)
                    return View("EditAttribute", data);

                if (data.AttributeID == 0)
                    await CatalogDataService.AddAttributeAsync(data);
                else
                    await CatalogDataService.UpdateAttributeAsync(data);

                return RedirectToAction("Edit", new { id = data.ProductID });
            }
            catch
            {
                ModelState.AddModelError("Error", "Lỗi hệ thống");
                return View("EditAttribute", data);
            }
        }
        /// <summary>
        /// Hiển thị trang xác nhận xóa thuộc tính của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng chứa thuộc tính</param>
        /// <param name="attributeId">Mã thuộc tính cần xóa</param>
        /// <returns>Trả về View xác nhận xóa thuộc tính</returns>
        public async Task<IActionResult> DeleteAttribute(int id, int attributeId)
        {
            try
            {
                await CatalogDataService.DeleteAttributeAsync(attributeId);
                return RedirectToAction("Edit", new { id });
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return RedirectToAction("Edit", new { id });
            }
        }

        /// <summary>
        /// Hiển thị danh sách hình ảnh của một mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần xem danh sách hình ảnh</param>
        /// <returns>Trả về View hiển thị danh sách hình ảnh của mặt hàng</returns>
        public async Task<IActionResult> ListPhotos(int id)
        {
            try { 
            ViewBag.ProductID = id;

            var data = await CatalogDataService.ListPhotosAsync(id);

            return PartialView(data); // dùng partial giống Attribute
        }catch  (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View();
            }
        }

        /// <summary>
        /// Hiển thị trang thêm mới hình ảnh cho mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng cần thêm hình ảnh</param>
        /// <returns>Trả về View tải lên hoặc nhập thông tin hình ảnh</returns>
        public IActionResult CreatePhoto(int id)
        {
            var model = new ProductPhoto()
            {
                ProductID = id,
                PhotoID = 0,
                DisplayOrder = 1,
                IsHidden = false
            };
            return View("EditPhoto", model);
        }

        /// <summary>
        /// Hiển thị trang cập nhật hình ảnh của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng chứa hình ảnh cần sửa</param>
        /// <param name="photoId">Mã hình ảnh cần chỉnh sửa</param>
        /// <returns>Trả về View cập nhật thông tin hình ảnh</returns>
        public async Task<IActionResult> EditPhoto(int id, int photoId)
        {
            try { 
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null)
                return RedirectToAction("Edit", new { id });

            return View(model);
        }catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return RedirectToAction("Edit", new { id });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            try
            {
                if (uploadPhoto != null && uploadPhoto.Length > 0)
                {
                    // XÓA ẢNH CŨ
                    if (!string.IsNullOrEmpty(data.Photo))
                    {
                        string oldPath = Path.Combine(
                            Directory.GetCurrentDirectory(),
                            "wwwroot/images/products",
                            data.Photo
                        );

                        if (System.IO.File.Exists(oldPath))
                            System.IO.File.Delete(oldPath);
                    }

                    // TẠO FILE MỚI
                    string fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";

                    string folder = Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot/images/products"
                    );

                    if (!Directory.Exists(folder))
                        Directory.CreateDirectory(folder);

                    string filePath = Path.Combine(folder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    data.Photo = fileName;
                }

                if (data.PhotoID == 0)
                    await CatalogDataService.AddPhotoAsync(data);
                else
                    await CatalogDataService.UpdatePhotoAsync(data);

                return Redirect($"/Product/Edit/{data.ProductID}#photos");
            }
            catch
            {
                return View("EditPhoto", data);
            }
        }

        /// <summary>
        /// Hiển thị trang xác nhận xóa hình ảnh của mặt hàng
        /// </summary>
        /// <param name="id">Mã mặt hàng chứa hình ảnh</param>
        /// <param name="photoId">Mã hình ảnh cần xóa</param>
        /// <returns>Trả về View xác nhận xóa hình ảnh</returns>
        public async Task<IActionResult> DeletePhoto(int id, int photoId)
        {
            try
            {
                await CatalogDataService.DeletePhotoAsync(photoId);
                return Redirect($"/Product/Edit/{id}#photos");
            }
            catch (Exception ex)
            {
                //Ghi lại log lỗi ex.Message, ex.StackTrace
                ModelState.AddModelError("Errol", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return Redirect($"/Product/Edit/{id}#photos");
            }
        }
    }
}