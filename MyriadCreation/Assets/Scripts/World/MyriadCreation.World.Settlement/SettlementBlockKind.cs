namespace MyriadCreation.World.Settlement
{
public enum SettlementBlockKind
{
	District,
	Market,
	Warehouse,
	Workshop,
	Wall,
	RoadNetwork,
	Port,
	Temple,
	University,
	Barracks,
	Field,
	Mine,
	Waterworks,
	Palace,
	Administration,
	Building,
	Other,
	// 追加而不重排既有枚举，避免旧存档中的数值含义变化。
	GuildHall,
	Farm,
	Manor
}
}
