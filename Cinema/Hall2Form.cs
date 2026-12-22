using System;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class Hall2Form : HallBaseForm
    {
        protected override int RowsCount => 8;
        protected override int SeatsPerRow => 10;
        protected override int[] VipRows => new[] { 7 };

        public Hall2Form() : base("Папина кассета — Зал 2 (8×10, VIP 7)")
        {
        }
    }
}