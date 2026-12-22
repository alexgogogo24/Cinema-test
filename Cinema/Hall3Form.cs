using System;
using Microsoft.Extensions.Configuration;

namespace CinemaApp.UI
{
    public class Hall3Form : HallBaseForm
    {
        protected override int RowsCount => 6;
        protected override int SeatsPerRow => 10;
        protected override int[] VipRows => Array.Empty<int>();

        public Hall3Form() : base("Папина кассета — Зал 3 (6×10)")
        {
        }
    }
}