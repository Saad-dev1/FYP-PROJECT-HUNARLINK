import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { AuthLayout, type AuthHighlight } from "../../auth/components/AuthLayout";
import { ArrowIcon, EyeIcon, LockIcon, MailIcon, ShieldIcon } from "../../auth/components/authIcons";
import { TextField } from "../../../components/ui/TextField";
import { Button } from "../../../components/ui/Button";
import { useAuth } from "../../../context/AuthContext";
import { extractErrorMessage } from "../../../api/httpClient";
import authFormStyles from "../../auth/components/AuthForm.module.css";
import styles from "./ForgotPasswordPage.module.css";

type Step = "request" | "reset";

const highlights: AuthHighlight[] = [
  { icon: <MailIcon />, title: "Code on its way", text: "Arrives in under a minute." },
  { icon: <ShieldIcon />, title: "Your credits stay safe", text: "Nothing changes until you confirm it's you." },
];

export function ForgotPasswordPage() {
  const { forgotPassword, resetPassword } = useAuth();
  const navigate = useNavigate();

  const [step, setStep] = useState<Step>("request");
  const [emailOrPhone, setEmailOrPhone] = useState("");
  const [maskedTarget, setMaskedTarget] = useState("");
  const [code, setCode] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);

  const [fieldErrors, setFieldErrors] = useState<{ emailOrPhone?: string; code?: string; newPassword?: string }>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [info, setInfo] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isResending, setIsResending] = useState(false);
  const [secondsLeft, setSecondsLeft] = useState(0);

  useEffect(() => {
    if (secondsLeft <= 0) return;
    const timer = setInterval(() => setSecondsLeft((s) => Math.max(0, s - 1)), 1000);
    return () => clearInterval(timer);
  }, [secondsLeft]);

  async function handleRequest(event: FormEvent) {
    event.preventDefault();
    setFormError(null);
    if (!emailOrPhone.trim()) {
      setFieldErrors({ emailOrPhone: "Enter your email or phone number." });
      return;
    }
    setFieldErrors({});

    setIsSubmitting(true);
    try {
      const result = await forgotPassword(emailOrPhone.trim());
      setMaskedTarget(result.maskedTarget);
      setSecondsLeft(result.resendCooldownSeconds);
      setStep("reset");
      setInfo(null);
    } catch (error) {
      setFormError(extractErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  function validateReset(): boolean {
    const errors: typeof fieldErrors = {};
    if (!/^\d{4}$/.test(code)) errors.code = "Enter the 4-digit code we sent.";
    if (!newPassword) {
      errors.newPassword = "Enter a new password.";
    } else if (newPassword.length < 8) {
      errors.newPassword = "Password must be at least 8 characters.";
    }
    setFieldErrors(errors);
    return Object.keys(errors).length === 0;
  }

  async function handleReset(event: FormEvent) {
    event.preventDefault();
    setFormError(null);
    if (!validateReset()) return;

    setIsSubmitting(true);
    try {
      await resetPassword({ emailOrPhone: emailOrPhone.trim(), code, newPassword });
      navigate("/login", {
        replace: true,
        state: { notice: "Password updated. Log in with your new password." },
      });
    } catch (error) {
      setFormError(extractErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleResend() {
    setFormError(null);
    setInfo(null);
    setIsResending(true);
    try {
      const result = await forgotPassword(emailOrPhone.trim());
      setMaskedTarget(result.maskedTarget);
      setSecondsLeft(result.resendCooldownSeconds);
      setInfo("A new code is on its way.");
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
      eyebrow="Account recovery"
      highlights={highlights}
      heroHeadline={
        <>
          It happens to
          <br />
          <em>everyone.</em>
        </>
      }
      heroBody="Enter your registered email or phone and we'll send a reset code in under a minute."
    >
      {step === "request" ? (
        <>
          <h1 className={authFormStyles.title}>Reset your password</h1>
          <p className={authFormStyles.subtitle}>We'll send a 4-digit code to confirm it's you.</p>

          {formError && (
            <div className={authFormStyles.formError} role="alert">
              {formError}
            </div>
          )}

          <form onSubmit={handleRequest} noValidate>
            <TextField
              tone="soft"
              leadingIcon={<MailIcon />}
              label="Email or phone"
              type="text"
              autoComplete="username"
              placeholder="ayesha@example.com"
              value={emailOrPhone}
              onChange={(e) => setEmailOrPhone(e.target.value)}
              error={fieldErrors.emailOrPhone}
              disabled={isSubmitting}
            />
            <Button type="submit" fullWidth isLoading={isSubmitting} className={authFormStyles.submit}>
              Send reset code
              <ArrowIcon />
            </Button>
          </form>

          <div className={authFormStyles.divider}>
            <span>Remembered it?</span>
          </div>
          <Link to="/login" className={authFormStyles.altBtn}>
            Back to login
          </Link>
        </>
      ) : (
        <>
          <h1 className={authFormStyles.title}>Enter your new password</h1>
          <p className={authFormStyles.subtitle}>
            We sent a 4-digit code to {maskedTarget || emailOrPhone}. Enter it below with your new password.
          </p>

          {formError && (
            <div className={authFormStyles.formError} role="alert">
              {formError}
            </div>
          )}
          {info && <div className={styles.info}>{info}</div>}

          <form onSubmit={handleReset} noValidate>
            <TextField
              tone="soft"
              leadingIcon={<ShieldIcon />}
              label="Reset code"
              type="text"
              inputMode="numeric"
              autoComplete="one-time-code"
              maxLength={4}
              placeholder="0000"
              value={code}
              onChange={(e) => setCode(e.target.value.replace(/\D/g, "").slice(0, 4))}
              error={fieldErrors.code}
              disabled={isSubmitting}
            />

            <TextField
              tone="soft"
              leadingIcon={<LockIcon />}
              label="New password"
              type={showPassword ? "text" : "password"}
              autoComplete="new-password"
              placeholder="At least 8 characters"
              trailing={
                <button
                  type="button"
                  className={authFormStyles.eyeToggle}
                  onClick={() => setShowPassword((v) => !v)}
                  aria-label={showPassword ? "Hide password" : "Show password"}
                  aria-pressed={showPassword}
                  disabled={isSubmitting}
                >
                  <EyeIcon off={showPassword} />
                </button>
              }
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              error={fieldErrors.newPassword}
              disabled={isSubmitting}
            />

            <Button type="submit" fullWidth isLoading={isSubmitting} className={authFormStyles.submit}>
              Reset password
              <ArrowIcon />
            </Button>
          </form>

          <p className={styles.resendRow}>
            {secondsLeft > 0 ? (
              <>
                Resend code in{" "}
                <b className={styles.mono}>
                  {minutes}:{seconds}
                </b>
              </>
            ) : (
              <button type="button" className={authFormStyles.link} onClick={handleResend} disabled={isResending}>
                {isResending ? "Sending…" : "Resend code"}
              </button>
            )}
          </p>

          <Link to="/login" className={authFormStyles.altBtn}>
            Back to login
          </Link>
        </>
      )}
    </AuthLayout>
  );
}
