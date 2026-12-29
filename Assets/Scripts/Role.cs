public enum Role
{
	Player,
	Referee
}

public static class GameState
{
	private static readonly string[] PlayerNames =
	{
		"Łukasz", "Franek", "Michał", "Kuba", "Kinga", "Grzesiu", "Hubert", "Piotrek"
	};

	public static Role CurrentRole = Role.Player;

	public static Tournament Tournament = new Tournament(PlayerNames);

	// Reset całej gry: turniej, fabuła, ciekawostki i postęp sędziego. Rola zostaje.
	public static void ResetProgress()
	{
		Tournament = new Tournament(PlayerNames);
		StoryDialogs.Reset();
		ChessGame.ForgetProgress();
		Story.Reset();
		Referee.Reset();
	}
}
