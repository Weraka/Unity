public enum Result
{
	None,
	WhiteWins,
	Draw,
	BlackWins
}

public class Pairing
{
	public Player White { get; }
	public Player Black { get; }
	public Result Result { get; set; } = Result.None;

	// Prawdziwy wynik partii (dla sędziego). Result to to, co wpisano do komputera.
	public Result ActualResult { get; set; } = Result.None;

	// Para na jedną deskę
	public Pairing(Player white, Player black)
	{
		White = white;
		Black = black;
	}
}
