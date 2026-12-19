using System;

namespace MyriadCreation.Simulation.Units
{
[Serializable]
public class UnitFunding
{
	public UnitFundingSource source = UnitFundingSource.NationalTreasury;

	public int payerCharacterId = -1;

	public float moneyPaid;

	public float foodPaid;

	public int horsesPaid;

	public int horseGoodsId = UnitProvisioningCost.InvalidGoodsId;

	/// <summary>实际支付的通用驮畜；旧档缺省为零数量与无效货号。</summary>
	public int packAnimalsPaid;

	public int packAnimalGoodsId = UnitProvisioningCost.InvalidGoodsId;

	public int currencyGoodsId = UnitProvisioningCost.InvalidGoodsId;

	public int foodGoodsId = UnitProvisioningCost.InvalidGoodsId;
}
}
