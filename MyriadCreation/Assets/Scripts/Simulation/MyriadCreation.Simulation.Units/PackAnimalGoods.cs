using MyriadCreation.Content.Definitions;

namespace MyriadCreation.Simulation.Units
{
public static class PackAnimalGoods
{
	public static bool TryGetKind(int goodsId, out PackAnimalKind kind)
	{
		switch (goodsId)
		{
		case 20:
			kind = PackAnimalKind.Horse;
			return true;
		case 21:
			kind = PackAnimalKind.Ox;
			return true;
		case 23:
			kind = PackAnimalKind.Camel;
			return true;
		case 24:
			kind = PackAnimalKind.Donkey;
			return true;
		case 25:
			kind = PackAnimalKind.Mule;
			return true;
		case 26:
			kind = PackAnimalKind.Yak;
			return true;
		case 27:
			kind = PackAnimalKind.Reindeer;
			return true;
		case 28:
			kind = PackAnimalKind.Llama;
			return true;
		default:
			kind = PackAnimalKind.Exotic;
			return false;
		}
	}

	/// <summary>单位动物卸回区域实货时使用的稳定反向映射；Exotic 没有可伪造的货号。</summary>
	public static bool TryGetGoodsId(PackAnimalKind kind, out int goodsId)
	{
		switch (kind)
		{
		case PackAnimalKind.Horse:
			goodsId = 20;
			return true;
		case PackAnimalKind.Ox:
			goodsId = 21;
			return true;
		case PackAnimalKind.Camel:
			goodsId = 23;
			return true;
		case PackAnimalKind.Donkey:
			goodsId = 24;
			return true;
		case PackAnimalKind.Mule:
			goodsId = 25;
			return true;
		case PackAnimalKind.Yak:
			goodsId = 26;
			return true;
		case PackAnimalKind.Reindeer:
			goodsId = 27;
			return true;
		case PackAnimalKind.Llama:
			goodsId = 28;
			return true;
		default:
			goodsId = -1;
			return false;
		}
	}
}
}
