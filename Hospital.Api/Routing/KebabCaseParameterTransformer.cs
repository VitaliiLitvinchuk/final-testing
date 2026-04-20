using Hospital.Api.Extensions;
using Microsoft.AspNetCore.Routing;

namespace Hospital.Api.Routing;

public class KebabCaseParameterTransformer : IOutboundParameterTransformer
{
    public string? TransformOutbound(object? value)
    {
        return value == null ? null : value.ToString()!.ToKebabCase();
    }
}
