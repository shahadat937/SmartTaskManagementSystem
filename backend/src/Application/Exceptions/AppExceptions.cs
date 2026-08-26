namespace SmartTaskManagement.Application.Exceptions;

public class NotFoundException : Exception
{
    public NotFoundException(string entity, object key) : base($"{entity} with id '{key}' was not found.") { }
}

public class ValidationAppException : Exception
{
    public IDictionary<string, string[]> Errors { get; }
    public ValidationAppException(IDictionary<string, string[]> errors) : base("Validation failed")
    {
        Errors = errors;
    }
}

public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "You do not have permission to perform this action.") : base(message) { }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
