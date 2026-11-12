using System;
using System.Collections.Generic;
using System.Text;

namespace AEPW.Application.DTOs.Review
{
    public class ZeroRawValueBaselineCheckDTO
    {
        public long MetricId { get; set;  }
        public string MetricCode { get; set;  }
        public decimal? RawValue { get; set;  }
        public decimal? BaselinePct { get; set;  }
        public string? PromptMessage { get; set;  }
    }
}
