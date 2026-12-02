namespace CampusBook.Core.Exceptions;

/// <summary>Base type; the API maps each subtype to an HTTP status code.</summary>
public abstract class CampusBookException(string message) : Exception(message);

/// <summary>Maps to 404.</summary>
public class NotFoundException(string message) : CampusBookException(message);

/// <summary>Maps to 400.</summary>
public class BusinessRuleException(string message) : CampusBookException(message);

/// <summary>Maps to 409: the resource is already booked for an overlapping slot.</summary>
public class BookingConflictException(string message) : CampusBookException(message);

/// <summary>Maps to 403: e.g. a member trying to cancel someone else's booking.</summary>
public class ForbiddenException(string message) : CampusBookException(message);
