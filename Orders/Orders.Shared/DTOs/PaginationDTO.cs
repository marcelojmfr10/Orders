using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Orders.Shared.DTOs
{
    public class PaginationDTO
    {
        public int Id { get; set; }
        private int _page = 1;
        private int _recordsNumber = 10;

        public int Page { get => _page; set => _page = value < 1 ? 1 : value; }
        public int RecordsNumber { get => _recordsNumber; set => _recordsNumber = value < 1 ? 10 : value; }
        public string? Filter { get; set; }
        public string? CategoryFilter { get; set; }
    }
}