using Xunit;

namespace Services.Tests;

// Test helper: returns the messages a ValidationCollector has gathered, so tests can check them.
// It uses the collector's public methods, so the production code does not change just for tests. (havent learned this so added explanation comments)
public static class ValidationErrors
{
    public static IReadOnlyList<string> Of(ValidationCollector validation)
    {
        // No problems found: return an empty list.
        if (!validation.HasErrors)
        {
            return [];
        }

        // ThrowIfAny throws an exception that holds all the messages.
        // Assert.Throws checks the exception type and gives the exception back to us.
        return Assert.Throws<ValidationFailedException>(validation.ThrowIfAny).Errors;
    }
}