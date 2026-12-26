using HealLink.Domain.PatientDoctorSubscriptions;

namespace HealLink.Contracts.Doctors;

public static class SubscriptionMappingExtensions
{
    public static IEnumerable<SubscriptionHistoryResponse> ToSubscriptionHistoryResponse(this IEnumerable<PatientDoctorSubscription> subscriptions)
    {
        var result = subscriptions.Select(sub =>
        {
            var endDate = sub.ExpiryDate ?? sub.SubscribedAt;
            return new SubscriptionHistoryResponse
            (
                PatientId: sub.PatientId,
                PatientName: sub.Patient.User.NameToShow,
                StartDate: sub.SubscribedAt,
                EndDate: endDate,
                TotalHours: (int)(endDate - sub.SubscribedAt).TotalHours
            );
        });

        return result;
    }
}