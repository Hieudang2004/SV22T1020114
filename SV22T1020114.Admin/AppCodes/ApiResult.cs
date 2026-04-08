namespace SV22T1020114.Admin
{
    /// <summary>
    /// Ctor
    /// </summary>
    public class ApiResult
    {
        /// <summary>
        /// Trả về mã kết quả và thông báo lỗi (nếu có) cho các API
        /// </summary>
        /// <param name="code"></param>
        /// <param name="message"></param>
        public ApiResult(int code, string message = "")
        {
            Code = code;
            Message = message;
        }

        /// <summary>
        /// Mã kết quả trả về (qui ước 0 tức là lỗi hoặc không thành công)
        /// </summary>
        public int Code { get; set; }

        /// <summary>
        /// Thông báo lỗi (nếu có)
        /// </summary>
        public string Message { get; set; } = "";
    }
}
