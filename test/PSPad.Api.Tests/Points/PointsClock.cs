using Microsoft.Extensions.DependencyInjection;
using PSPad.Abstractions;
using PSPad.Api.Identity;
using PSPad.TestInfrastructure;

namespace PSPad.Api.Tests.Points;

sealed class PointsClock : IClock
{
    public static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    public static DateOnly Today => DateOnly.FromDateTime(Now.UtcDateTime);

    public DateTimeOffset UtcNow => Now;

    public static ApiFactory Factory(MongoFixture fixture, IKeycloakAdminClient? keycloak = null) =>
        new(fixture, keycloak, testServices: services => services.AddSingleton<IClock>(new PointsClock()));
}
