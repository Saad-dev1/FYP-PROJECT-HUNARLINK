namespace HunarLink.Shared.Wrappers;

/// <summary>
/// Uniform envelope for every API response so the frontend can rely on one
/// shape whether a call succeeds or fails, instead of branching on status
/// code alone.
/// </summary>
/// <typeparam name="T">Type of the payload returned on success.</typeparam>
public class ApiResponse<T>
{
    public bool Success { get; set; }

    public T? Data { get; set; }

    public string? Message { get; set; }

    public List<string> Errors { get; set; } = new();

    public static ApiResponse<T> SuccessResponse(T data, string? message = null) => new()
    {
        Success = true,
        Data = data,
        Message = message
    };

    public static ApiResponse<T> FailureResponse(string message, List<string>? errors = null) => new()
    {
        Success = false,
        Message = message,
        Errors = errors ?? new List<string>()
    };
}
