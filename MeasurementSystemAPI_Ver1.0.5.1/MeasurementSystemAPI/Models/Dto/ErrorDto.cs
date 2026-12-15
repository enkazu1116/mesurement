using System.ComponentModel.DataAnnotations;

namespace MeasurementSystemAPI.Models.Dto
{
    public class ApiErrorResponse
    {
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public static class ApiErrorCodes
    {
        public const string LoginIdDuplicate = "LOGIN_ID_DUPLICATE";
        public const string RoleNotFound = "ROLE_NOT_FOUND";
        public const string AddUserFailed = "ADD_USER_FAILED";
        public const string PasswordInvalid = "PASSWORD_INVALID";
    }
}
