namespace RepositoryContracts;

/// The data server refused a save because the item already exists (a unique index conflict).
public class AlreadyExistsException(string message) : Exception(message);