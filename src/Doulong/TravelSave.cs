namespace Doulong;

internal sealed record TravelSave(TravelTicket? Active, TravelVisit[] Visits, TravelArrival? Pending, TravelArrival? Latest, TravelProvisions? Packed = null);
