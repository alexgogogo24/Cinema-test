using System;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class Hall1Form : HallBaseForm
    {
        protected override int RowsCount => 10;
        protected override int SeatsPerRow => 12;
        protected override int[] VipRows => new[] { 8, 9 };

        public Hall1Form() : base("Папина кассета - Зал 1 (10×12, VIP 8–9)")
        {
        }
    }
}