namespace ApiContracts.Country;

/// Tells dashboard  a country has a request waiting (Pending) or sent back (Returned).
/// Only ids and a status, never the proposed data. :P
public class OpenCountryRequestDto
{
    public int ItemId { get; set; }
    public required string Status { get; set; }
}