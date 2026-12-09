from pathlib import Path

import joblib
import numpy as np
import pandas as pd
from sklearn.linear_model import LogisticRegression
from sklearn.metrics import accuracy_score, classification_report, roc_auc_score
from sklearn.model_selection import train_test_split
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import StandardScaler

MODEL_VERSION = "risk-logreg-v1.0-synthetic"
FEATURE_NAMES = [
    "expired_late_cert_share",
    "failed_check_rate",
    "correction_requests_per_submission",
    "late_shipment_rate",
    "months_active",
]

OUTPUT_PATH = Path(__file__).resolve().parent / "supplier_risk_model.joblib"


def generate_synthetic_suppliers(n_samples: int = 2000, seed: int = 42) -> pd.DataFrame:
    """Create reproducible synthetic supplier compliance/delivery history."""
    rng = np.random.default_rng(seed)

    expired_late_cert_share = np.clip(rng.beta(1.5, 5.0, n_samples), 0.0, 1.0)
    failed_check_rate = np.clip(rng.beta(1.6, 4.5, n_samples), 0.0, 1.0)
    correction_requests_per_submission = np.clip(
        rng.gamma(shape=1.4, scale=0.65, size=n_samples), 0.0, 5.0
    )
    late_shipment_rate = np.clip(rng.beta(1.5, 5.5, n_samples), 0.0, 1.0)
    months_active = rng.integers(1, 96, size=n_samples)

    # Synthetic risk log-odds formula + realistic label noise
    logits = (
        -2.3
        + 3.2 * expired_late_cert_share
        + 3.6 * failed_check_rate
        + 0.9 * correction_requests_per_submission
        + 2.2 * late_shipment_rate
        - 0.015 * months_active
        + rng.normal(0.0, 0.45, size=n_samples)
    )
    probs = 1.0 / (1.0 + np.exp(-logits))
    high_risk = (probs >= 0.5).astype(int)

    return pd.DataFrame(
        {
            "expired_late_cert_share": np.round(expired_late_cert_share, 4),
            "failed_check_rate": np.round(failed_check_rate, 4),
            "correction_requests_per_submission": np.round(
                correction_requests_per_submission, 4
            ),
            "late_shipment_rate": np.round(late_shipment_rate, 4),
            "months_active": months_active,
            "high_risk": high_risk,
        }
    )


def train_and_save() -> None:
    """Train LogisticRegression risk pipeline on synthetic data and save artifact."""
    df = generate_synthetic_suppliers()
    X = df[FEATURE_NAMES]
    y = df["high_risk"]

    X_train, X_test, y_train, y_test = train_test_split(
        X, y, test_size=0.2, random_state=42, stratify=y
    )

    pipeline = Pipeline(
        steps=[
            ("scaler", StandardScaler()),
            ("clf", LogisticRegression(random_state=42, max_iter=500)),
        ]
    )
    pipeline.fit(X_train, y_train)

    y_pred = pipeline.predict(X_test)
    y_prob = pipeline.predict_proba(X_test)[:, 1]
    acc = float(accuracy_score(y_test, y_pred))
    auc = float(roc_auc_score(y_test, y_prob))

    artifact = {
        "pipeline": pipeline,
        "feature_names": FEATURE_NAMES,
        "model_version": MODEL_VERSION,
        "metrics": {
            "accuracy": round(acc, 4),
            "roc_auc": round(auc, 4),
            "train_samples": len(X_train),
            "test_samples": len(X_test),
        },
    }
    joblib.dump(artifact, OUTPUT_PATH)

    print(f"Saved model: {OUTPUT_PATH}")
    print(f"Model version: {MODEL_VERSION}")
    print(f"Test Accuracy: {acc:.4f} | ROC-AUC: {auc:.4f}")
    print(classification_report(y_test, y_pred, digits=3))


if __name__ == "__main__":
    train_and_save()
