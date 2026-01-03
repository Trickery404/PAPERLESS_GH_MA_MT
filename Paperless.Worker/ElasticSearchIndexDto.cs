using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Paperless.Worker
{
    public class SearchIndexDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; }
        public string Content { get; set; } // Der OCR Text
    }
}
