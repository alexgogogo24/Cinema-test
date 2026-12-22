using System;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class Hall4Form : HallBaseForm
    {
        protected override int RowsCount => 4;
        protected override int SeatsPerRow => 6;
        protected override int[] VipRows => new[] { 1, 2, 3, 4 };

        public Hall4Form() : base("Папина кассета — Зал 4 (4×6, все VIP)")
        {
        }
    }
}