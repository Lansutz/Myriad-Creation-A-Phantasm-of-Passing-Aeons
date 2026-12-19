using System;

namespace MyriadCreation.World.Settlement
{
    public static class DerivedEconomicProperties
    {
        public static float Scarcity(float supply, float demand, float otherSupply) => 0f;
    }

    public sealed class SettlementBlock { }

    public sealed class SettlementData
    {
        public float population;
        public float tradePower;
        public bool hasMarket;
        public bool IsRuined;
        public SettlementMarket market;

        public SettlementMarket GetOrCreateMarket(Func<SettlementBlock, float> storageCapacity = null)
        {
            if (market == null) market = new SettlementMarket(100f);
            return market;
        }
    }
}
