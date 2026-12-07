using System;
using System.Collections.Generic;
using System.Text;

namespace AEPW.Application.DTOs.Review
{
    public class WeightedConfidenceScorePercentDTO
    {   
        public string MetricCode { get; set; }
        public decimal? WeightedConfidenceScore { get; set; }
        public decimal? WeightedConfidencePercent { get; set; }
        public decimal? EvidencedPercent { get; set; }

        public decimal? Evidenced { get; set; }
    }
}
