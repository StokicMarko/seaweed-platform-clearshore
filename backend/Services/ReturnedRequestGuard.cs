using Entities;

namespace Services;

public class ReturnedRequestGuard(IMyRequestsService myRequestsService) : IReturnedRequestGuard
{
    public async Task<ChangeRequest> GetEditableAsync(int id, ChangeTarget expectedTarget)
    {
        // Is it my request? (NotFoundException if it is somebody else's)
        ChangeRequest request = await myRequestsService.GetSingleAsync(id);

        if (request.Status != ChangeStatus.Returned)
        {
            throw new ValidationFailedException(["Only a returned request can be edited."]);
        }

        if (request.Type == ChangeType.Delete)
        {
            throw new ValidationFailedException(["A delete request has nothing to edit."]);
        }

        if (request.TargetType != expectedTarget)
        {
            throw new ValidationFailedException([$"Only a {Describe(expectedTarget)} request can be edited here."]);
        }

        return request;
    }

    // "media" keeps the message the media resubmit has today.
    private static string Describe(ChangeTarget target) => target switch
    {
        ChangeTarget.News => "news",
        ChangeTarget.Media => "media",
        ChangeTarget.CountryDeployment => "country",
        _ => target.ToString().ToLowerInvariant()
    };
}