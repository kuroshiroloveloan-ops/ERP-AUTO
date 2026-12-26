using System;
using System.Collections.Generic;
using System.Linq;

namespace DigiFlowErp.Modules.Copi06
{
    public class Copi06OrderLine
    {
        public int ExcelRow { get; set; }
        public bool HasValidOrderDate { get; set; }
        public DateTime OrderDate { get; set; }
        public string OrderDateErp { get; set; }
        public string CustomerPo { get; set; }
        public string RawItemCode { get; set; }
        public string ErpItemCode { get; set; }
        public string CustomerName { get; set; }
        public decimal QuantityPcs { get; set; }
        public decimal? ExpectedWeightKg { get; set; }
        public bool HasValidDeliveryDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public string DeliveryDateErp { get; set; }
        public string ExistingOrderType { get; set; }
        public string ExistingErpOrderNo { get; set; }

        public bool Selected { get; set; }
        public bool HasBlockingError { get; set; }
        public string ValidationWarning { get; set; }
        public string AppliedRuleNote { get; set; }
        public string AssignedOrderType { get; set; }
        public string AssignedErpOrderNo { get; set; }
        public string RunStatus { get; set; }

        public Copi06OrderLine()
        {
            OrderDateErp = "";
            CustomerPo = "";
            RawItemCode = "";
            ErpItemCode = "";
            CustomerName = "";
            DeliveryDateErp = "";
            ExistingOrderType = "";
            ExistingErpOrderNo = "";
            ValidationWarning = "";
            AppliedRuleNote = "";
            AssignedOrderType = "";
            AssignedErpOrderNo = "";
            RunStatus = "";
        }

        public string GetEffectiveErpOrderNo()
        {
            if (!string.IsNullOrEmpty(AssignedErpOrderNo)) return AssignedErpOrderNo;
            return ExistingErpOrderNo ?? "";
        }

        public string GetEffectiveOrderType(string defaultOrderType)
        {
            if (!string.IsNullOrEmpty(AssignedOrderType)) return AssignedOrderType;
            if (!string.IsNullOrEmpty(ExistingOrderType)) return ExistingOrderType;
            return string.IsNullOrEmpty(defaultOrderType) ? "2201" : defaultOrderType;
        }
    }

    public class Copi06OrderBatch
    {
        public string CustomerName { get; set; }
        public int CustomerTurnIndex { get; set; }
        public int TotalCustomerTurns { get; set; }
        public string OrderType { get; set; }
        public string CustomerCode { get; set; }
        public string OrderDateErp { get; set; }
        public string CustomerPo { get; set; }
        public List<Copi06OrderLine> Lines { get; set; }

        public Copi06OrderBatch()
        {
            CustomerName = "";
            CustomerTurnIndex = 1;
            TotalCustomerTurns = 1;
            OrderType = "2201";
            CustomerCode = "YW01";
            OrderDateErp = "";
            CustomerPo = "";
            Lines = new List<Copi06OrderLine>();
        }

        public decimal TotalQuantityPcs
        {
            get { return Lines.Sum(l => l.QuantityPcs); }
        }

        public decimal TotalExpectedWeightKg
        {
            get { return Lines.Sum(l => l.ExpectedWeightKg.HasValue ? l.ExpectedWeightKg.Value : 0m); }
        }

        public string CustomerNamesSummary
        {
            get
            {
                return string.Join(", ", Lines
                    .Select(l => l.CustomerName)
                    .Where(s => !string.IsNullOrEmpty(s))
                    .Distinct());
            }
        }
    }
}
