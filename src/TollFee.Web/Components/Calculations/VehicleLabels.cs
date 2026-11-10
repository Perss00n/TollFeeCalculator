using TollFee.Domain;

namespace TollFee.Web.Components.Calculations;

internal static class VehicleLabels
{
    public static string Get(VehicleType type) => type switch
    {
        VehicleType.Car => "Personbil",
        VehicleType.Motorcycle => "Motorcykel",
        VehicleType.Tractor => "Traktor",
        VehicleType.Emergency => "Utryckningsfordon",
        VehicleType.Diplomatic => "Diplomatfordon",
        VehicleType.Foreign => "Utländskt fordon",
        VehicleType.Military => "Militärt fordon",
        _ => "Okänd fordonstyp"
    };
}
