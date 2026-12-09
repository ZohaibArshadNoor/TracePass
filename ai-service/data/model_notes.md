# Supplier Risk Model Evaluation Notes

- **Model Version:** `risk-logreg-v1.0-synthetic`
- **Algorithm:** `scikit-learn` `StandardScaler` + `LogisticRegression`
- **Training Data:** 2,000 **synthetically generated** supplier profiles (`data/generate_synthetic.py`), not real historical factory audit outcomes.

## Input Features
1. `expired_late_cert_share` (0.0–1.0): Share of a supplier's certificates that expired or were renewed late.
2. `failed_check_rate` (0.0–1.0): Share of compliance check runs involving this supplier that failed.
3. `correction_requests_per_submission` (>= 0.0): Average auditor correction requests per product submission.
4. `late_shipment_rate` (0.0–1.0): Share of shipments delayed past expected dates.
5. `months_active` (>= 0): Months the supplier has operated on TracePass.

## Output & Interpretation
- **Score (`0–100`):** Predicted probability (`* 100`, rounded) of elevated compliance/delivery friction.
- **Bands:** `0–33` = `Low`, `34–66` = `Medium`, `67–100` = `High`.
- **Advisory Only:** Because labels are synthetic, scores are displayed strictly as informational risk indicators and never determine passport compliance or approval.
