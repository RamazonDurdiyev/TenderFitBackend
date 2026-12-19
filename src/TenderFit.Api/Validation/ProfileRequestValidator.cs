using TenderFit.Api.Contracts;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Api.Validation;

/// <summary>Validates the verdict request body.</summary>
internal static class ProfileRequestValidator
{
    /// <summary>Returns the profile or throws <see cref="RequestValidationException"/>.</summary>
    public static Profile Validate(ProfileRequest? request)
    {
        if (request is null)
        {
            throw new RequestValidationException(
                [new ValidationIssue(string.Empty, IssueCodes.InvalidType, "The request body must be a JSON object.")]);
        }

        List<ValidationIssue> issues = [];
        var profile = ProfileRules.Validate(
            request.Categories, request.Regions, request.MaxContractValue, ProfileFieldNames.Body, issues);
        return profile ?? throw new RequestValidationException(issues);
    }
}
