using System.Collections.Generic;
using Newtonsoft.Json;

namespace DVBANK
{
    public class Loan
    {
        [JsonProperty("id")]
        public string Id = string.Empty;

        [JsonProperty("product")]
        public string Product = string.Empty;

        [JsonProperty("principal")]
        public double Principal;

        [JsonProperty("balance")]
        public double Balance;

        [JsonProperty("payment")]
        public double Payment;

        [JsonProperty("interest")]
        public float Interest;

        [JsonProperty("scoreAtOpen")]
        public int ScoreAtOpen;

        [JsonProperty("missed")]
        public int Missed;

        [JsonProperty("nextDay")]
        public int NextDay;

        [JsonProperty("history")]
        public List<string> History = new List<string>();
    }

    public class LoanProduct
    {
        public string Name;
        public double Principal;

        public LoanProduct(string name, double principal)
        {
            Name = name;
            Principal = principal;
        }
    }
}
