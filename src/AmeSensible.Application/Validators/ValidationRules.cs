using AmeSensible.Application.Common;
using FluentValidation;

namespace AmeSensible.Application.Validators;

internal static class ValidationRules
{
    public static IRuleBuilderOptions<T, double> IsLatitude<T>(this IRuleBuilder<T, double> rule) =>
        rule.InclusiveBetween(-90, 90);

    public static IRuleBuilderOptions<T, double> IsLongitude<T>(this IRuleBuilder<T, double> rule) =>
        rule.InclusiveBetween(-180, 180);

    public static IRuleBuilderOptions<T, int> IsSearchDistance<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, SearchLimits.MaxDistanceInMeters);

    public static IRuleBuilderOptions<T, long> IsId<T>(this IRuleBuilder<T, long> rule) =>
        rule.GreaterThan(0);
}
