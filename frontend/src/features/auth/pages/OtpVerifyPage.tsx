import { useEffect, useRef, useState, type ClipboardEvent, type KeyboardEvent } from "react";
import { Navigate, useLocation, useNavigate } from "react-router-dom";
import { AuthLayout, type AuthHighlight } from "../components/AuthLayout";
import { CoinIcon, ShieldIcon } from "../components/authIcons";
import { Button } from "../../../components/ui/Button";
import { useAuth, dashboardPathForRole } from "../../../context/AuthContext";
import { extractErrorMessage } from "../../../api/httpClient";
import authFormStyles from "../components/AuthForm.module.css";
import styles from "./OtpVerifyPage.module.css";

const highlights: AuthHighlight[] = [
  { icon: <ShieldIcon />, title: "One account per person", text: "Keeps every member accountable." },
  { icon: <CoinIcon />, title: "Welcome credits next", text: "Granted as soon as you verify." },
];

const CODE_LENGTH = 4;

interface LocationState {
  emailOrPhone?: string;
  maskedPhone?: string;
  resendCooldownSeconds?: number;
}

export function OtpVerifyPage() {
  const { verifyOtp, resendOtp } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const state = (location.state as LocationState | null) ?? {};
  const { emailOrPhone, maskedPhone } = state;

  const [digits, setDigits] = useState<string[]>(Array(CODE_LENGTH).fill(""));
  const [formError, setFormError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isResending, setIsResending] = useState(false);
  const [resendInfo, setResendInfo] = useState<string | null>(null);
  const [secondsLeft, setSecondsLeft] = useState(state.resendCooldownSeconds ?? 60);

  const inputRefs = useRef<Array<HTMLInputElement | null>>([]);

  useEffect(() => {
    if (secondsLeft <= 0) return;
    const timer = setInterval(() => setSecondsLeft((s) => Math.max(0, s - 1)), 1000);
    return () => clearInterval(timer);
  }, [secondsLeft]);

  // No account to verify (e.g. direct navigation, or a page refresh that
  // dropped router state) — send them back to start the flow properly.
  if (!emailOrPhone) {
    return <Navigate to="/register" replace />;
  }

  async function submitCode(code: string) {
    setFormError(null);
    setIsSubmitting(true);
    try {
      const user = await verifyOtp({ emailOrPhone: emailOrPhone!, code });
      navigate(dashboardPathForRole(user.role), { replace: true });
    } catch (error) {
      setFormError(extractErrorMessage(error));
      setDigits(Array(CODE_LENGTH).fill(""));
      inputRefs.current[0]?.focus();
    } finally {
      setIsSubmitting(false);
    }
  }

  function handleDigitChange(index: number, rawValue: string) {
    const value = rawValue.replace(/\D/g, "").slice(-1);
    const next = [...digits];
    next[index] = value;
    setDigits(next);

    if (value && index < CODE_LENGTH - 1) {
      inputRefs.current[index + 1]?.focus();
    }

    if (next.every((d) => d !== "")) {
      submitCode(next.join(""));
    }
  }

  function handleKeyDown(index: number, event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === "Backspace" && !digits[index] && index > 0) {
      inputRefs.current[index - 1]?.focus();
    }
  }

  function handlePaste(event: ClipboardEvent<HTMLInputElement>) {
    const pasted = event.clipboardData.getData("text").replace(/\D/g, "").slice(0, CODE_LENGTH);
    if (!pasted) return;
    event.preventDefault();
    const next = Array(CODE_LENGTH).fill("");
    for (let i = 0; i < pasted.length; i++) next[i] = pasted[i];
    setDigits(next);
    inputRefs.current[Math.min(pasted.length, CODE_LENGTH - 1)]?.focus();
    if (pasted.length === CODE_LENGTH) submitCode(pasted);
  }

  async function handleResend() {
    setFormError(null);
    setResendInfo(null);
    setIsResending(true);
    try {
      const result = await resendOtp(emailOrPhone!);
      setSecondsLeft(result.resendCooldownSeconds);
      setResendInfo("A new code is on its way.");
      setDigits(Array(CODE_LENGTH).fill(""));
      inputRefs.current[0]?.focus();
    } catch (error) {
      setFormError(extractErrorMessage(error));
    } finally {
      setIsResending(false);
    }
  }

  const minutes = Math.floor(secondsLeft / 60);
  const seconds = String(secondsLeft % 60).padStart(2, "0");

  return (
    <AuthLayout
      eyebrow="Step 2 of 2"
      heroHeadline={
        <>
          Almost <em>there</em>
        </>
      }
      heroBody="A verified number keeps every account on HunarLink unique and accountable."
      highlights={highlights}
      step={{ current: 2, total: 2 }}
    >
      <h1 className={authFormStyles.title}>Verify your number</h1>
      <p className={authFormStyles.subtitle}>
        We sent a 4-digit code to {maskedPhone ?? emailOrPhone}.
      </p>

      {formError && (
        <div className={authFormStyles.formError} role="alert">
          {formError}
        </div>
      )}

      <div className={styles.digitRow}>
        {digits.map((digit, index) => (
          <input
            key={index}
            ref={(el) => {
              inputRefs.current[index] = el;
            }}
            className={styles.digitInput}
            inputMode="numeric"
            autoComplete="one-time-code"
            maxLength={1}
            value={digit}
            disabled={isSubmitting}
            onChange={(e) => handleDigitChange(index, e.target.value)}
            onKeyDown={(e) => handleKeyDown(index, e)}
            onPaste={handlePaste}
            aria-label={`Digit ${index + 1} of ${CODE_LENGTH}`}
          />
        ))}
      </div>

      <p className={styles.resendRow}>
        {secondsLeft > 0 ? (
          <>
            Resend code in <b className={styles.mono}>{minutes}:{seconds}</b>
          </>
        ) : (
          <button type="button" className={authFormStyles.link} onClick={handleResend} disabled={isResending}>
            {isResending ? "Sending…" : "Resend code"}
          </button>
        )}
      </p>
      {resendInfo && <p className={styles.resendInfo}>{resendInfo}</p>}

      <Button
        type="button"
        fullWidth
        className={authFormStyles.submit}
        isLoading={isSubmitting}
        onClick={() => submitCode(digits.join(""))}
        disabled={digits.some((d) => d === "")}
      >
        Verify &amp; continue
      </Button>
    </AuthLayout>
  );
}
