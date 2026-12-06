namespace CampusBook.Core.Exceptions;

// Base type; the API maps each subtype to an HTTP status code.
public abstract class CampusBookException(string message) : Exception(message);

// Maps to 404.
public class NotFoundException(string message) : CampusBookException(message);

// Maps to 400.
public class BusinessRuleException(string message) : CampusBookException(message);

// Maps to 409: the resource is already booked for an overlapping slot.
public class BookingConflictException(string message) : CampusBookException(message);

// Maps to 403: e.g. a member trying to cancel someone else's booking.
public class ForbiddenException(string message) : CampusBookException(message);
