namespace IronCaravan.Simulation
{
    public static class StarRating
    {
        public const int Max = 3;

        /// <summary>En az parçayla 3 yıldız; her "step" fazla parça bir yıldız düşürür, en az 1 kalır.</summary>
        public static int Rate(int used, int best, int step)
        {
            if (used <= best) return Max;
            int lost = (used - best + step - 1) / step;
            return lost >= Max ? 1 : Max - lost;
        }

        /// <summary>Kazanca göre yıldız; en az 1.</summary>
        public static int FromMoney(int money, int twoStars, int threeStars) =>
            money >= threeStars ? Max : money >= twoStars ? 2 : 1;
    }
}
