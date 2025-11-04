using FluentValidation;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.UserName).NotEmpty().WithMessage("User name is required");

            RuleFor(x => x.Password).NotEmpty().WithMessage("Password is required")
                .MinimumLength(5).WithMessage("Password is at least 5 character");

            RuleFor(x => x.ConfirmPassword).NotEmpty().WithMessage("Confirm password is required")
                .Equal(x => x.Password).WithMessage("Confirm password is incorrect");
            RuleFor(x => x.IsActive).NotEmpty().WithMessage("IsActive is required");
        }
    }
}
