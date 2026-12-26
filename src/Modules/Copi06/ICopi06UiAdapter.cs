using System;

namespace DigiFlowErp.Modules.Copi06
{
    public class Copi06FooterTotals
    {
        public decimal TotalQuantity { get; set; }
        public decimal TotalPackageWeightKg { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class Copi06BatchResult
    {
        public Copi06OrderBatch Batch { get; set; }
        public bool Success { get; set; }
        public bool Cancelled { get; set; }
        public bool Confirmed { get; set; }
        public bool WrittenToExcel { get; set; }
        public string FallbackExcelPath { get; set; }
        public string GeneratedErpOrderNo { get; set; }
        public decimal ErpTotalQty { get; set; }
        public decimal ErpTotalWeightKg { get; set; }
        public decimal ErpTotalAmount { get; set; }
        public string ErrorMessage { get; set; }

        public Copi06BatchResult()
        {
            FallbackExcelPath = "";
            GeneratedErpOrderNo = "";
            ErrorMessage = "";
        }
    }

    public interface ICopi06UiAdapter
    {
        void CheckCancelOrThrow();
        string EnsureConnectedAndReadyForInsert();
        void ClickAddNewOrder();
        string FillHeaderAndReadGeneratedOrderNo(string orderType, string orderDateErp, string customerCode, string customerPo);
        bool ActivateFirstGridRowAndDismissDuplicatePoWarning();
        void EnterGridLine(int lineIndex, Copi06OrderLine line, string targetUnit, string targetPricingUnit, decimal expectedCumulativeQty);
        Copi06FooterTotals ReadFooterTotals();
        string ClickSaveOrder();
        void ClickConfirmOrder();
    }
}
