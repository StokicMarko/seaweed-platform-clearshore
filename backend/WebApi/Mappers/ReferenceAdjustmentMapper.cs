using ApiContracts.Reference;
using Services;

namespace WebApi.Mappers;

public static class ReferenceAdjustmentMapper
{
    public static ReferenceAdjustmentCommand ToCommand(ReferenceAdjustmentRequestDto request)
    {
        // IsDefined also rejects numbers such as "5", which Enum.TryParse would accept.
        if (!Enum.TryParse(request.Direction, ignoreCase: true, out AdjustmentDirection direction)
            || !Enum.IsDefined(direction))
        {
            throw new ValidationFailedException(["Choose whether to add or subtract."]);
        }

        return new ReferenceAdjustmentCommand { Direction = direction, Kilometers = request.Kilometers };
    }
}