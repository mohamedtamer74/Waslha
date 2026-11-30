namespace Templete.Domain.Entities.Bases
{
    public class ApiResponse<T>
    {

        public bool Success { get; set; }
        public T Data { get; set; }
        public string Message { get; set; }
        public int StatusCode { get; set; }
        public ErrorResponse? Error { get; set; }
        public ApiResponse(T data)
        {
            Success = true;
            Data = data;
            Message = "Success";
            StatusCode = 200;
        }
        public ApiResponse(string message, bool success, Exception? errorException = null)
        {
            Success = success;
            Message = message;
            Error = errorException != null ? new ErrorResponse(errorException) : null;
        }

        public ApiResponse(string message, bool success, int statusCode, Exception? errorException = null)
        {
            Success = success;
            Message = message;
            StatusCode = statusCode;
            Error = errorException != null ? new ErrorResponse(errorException) : null;
        }
    }
    public class ErrorResponse
    {
        public string? Message { get; set; }
        public string? InnerException { get; set; }
        public string? Type { get; set; }

        public ErrorResponse(Exception ex)
        {
            Message = ex.Message;
            InnerException = ex.InnerException?.Message;
            Type = ex.GetType().Name;
        }
    }
}
