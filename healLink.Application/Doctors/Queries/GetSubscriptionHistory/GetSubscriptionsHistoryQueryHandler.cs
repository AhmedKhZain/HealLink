using Common.Errors;
using Common.ResultOf;
using healLink.Application.Common.Interfaces.Repositories;
using MediatR;

namespace HealLink.Contracts.Doctors;

public class GetSubscriptionsHistoryQueryHandler 
    (ISubscriptionRepository subscriptionRepository): IRequestHandler<GetSubscriptionHistoryQuery, ResultOf<IEnumerable<SubscriptionHistoryResponse>>>
{
    public async Task<ResultOf<IEnumerable<SubscriptionHistoryResponse>>> Handle(GetSubscriptionHistoryQuery request, CancellationToken cancellationToken)
    {
        var subscriptions = await subscriptionRepository.GetDoctorHistoryByIdAsync(request.DoctorId);

        if (subscriptions == null || !subscriptions.Any())
            return Error.NotFound(description: "there is no subscriptions with the Sended Doctor Id");

        var result= subscriptions.ToSubscriptionHistoryResponse();


        return result.ToResultOf();
    }


}
