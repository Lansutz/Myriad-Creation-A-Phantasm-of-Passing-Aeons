namespace MyriadCreation.Simulation.Systems
{
public struct KnownCharacterInfo
{
	public KnownCharacterInfo()
	{
		observerRealmId = 0;
		characterId = 0;
		characterRealmId = -1;
		knownSettlementAnchorId = -1;
		lastSeenDay = 0;
		source = "";
		viaTitle = "";
	}

	public int observerRealmId;

	public int characterId;

	/// <summary>被观察者当时的所属政权（-1=未知/旧档）；用于判断"是否仍在观察者视野内"。</summary>
	public int characterRealmId = -1;

	public int knownSettlementAnchorId;

	public int lastSeenDay;

	public string source;

	/// <summary>D217：通过哪个具体头衔/官职挂接到政权知识；空 = 非头衔渠道（传闻/事件/外交等）。</summary>
	public string viaTitle;
}
}
