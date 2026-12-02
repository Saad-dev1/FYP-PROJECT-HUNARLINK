import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { TextField } from "../../../components/ui/TextField";
import { Button } from "../../../components/ui/Button";
import { AuthLayout, type AuthHighlight } from "../components/AuthLayout";
import { ArrowIcon, CoinIcon, EyeIcon, LockIcon, MailIcon, ShieldIcon, SwapIcon } from "../components/authIcons";
import { useAuth, dashboardPathForRole } from "../../../context/AuthContext";
import { extractErrorMessage } from "../../../api/httpClient";
import authFormStyles from "../components/AuthForm.module.css";
import styles from "./LoginPage.module.css";

interface LocationState {
  from?: { pathname: string };
  /** One-off success message shown after e.g. a password reset redirects here. */
  notice?: string;
}

const highlights: AuthHighlight[] = [
  { icon: <CoinIcon />, title: "Earn with your skills", text: "Help a neighbour, collect credits." },
  { icon: <SwapIcon />, title: "Spend on what you need", text: "Swap credits for services nearby." },
  { icon: <ShieldIcon />, title: "Credits held safely", text: "Released only when the job is done." },
];

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [emailOrPhone, setEmailOrPhone] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [keepMeSignedIn, setKeepMeSignedIn] = useState(true);
  const [fieldErrors, setFieldErrors] = useState<{ emailOrPhone?: string; password?: string }>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const notice = (location.state as LocationState | null)?.notice ?? null;

  function validate(): boolean {
    const errors: typeof fieldErrors = {};
    if (!emailOrPhone.trim()) errors.emailOrPhone = "Enter your email or phone number.";
    if (!password) errors.password = "Enter your password.";
    setFieldErrors(errors);
    return Object.keys(errors).length === 0;
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setFormError(null);

    if (!validate()) return;

    setIsSubmitting(true);
    try {
      const user = await login({ emailOrPhone, password, keepMeSignedIn });
      const redirectTo = (location.state as LocationState | null)?.from?.pathname ?? dashboardPathForRole(user.role);
      navigate(redirectTo, { replace: true });
    } catch (error) {
      setFormError(extractErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AuthLayout
      eyebrow="Community skill exchange"
      heroHeadline={
        <>
          Good to see
          <br />
          you <em>again.</em>
        </>
      }
      heroBody="Your credits, active jobs, and bids are exactly where you left them."
      highlights={highlights}
    >
      <h1 className={authFormStyles.title}>Welcome back</h1>
      <p className={authFormStyles.subtitle}>Log in to see requests, bids, and your credit balance.</p>

      {notice && (
        <div className={authFormStyles.formNotice} role="status">
          {notice}
        </div>
      )}

      {formError && (
        <div className={authFormStyles.formError} role="alert">
          {formError}
        </div>
      )}

      <form onSubmit={handleSubmit} noValidate>
        <TextField
          tone="soft"
          label="Email or phone"
          type="text"
          autoComplete="username"
          placeholder="ayesha@example.com"
          leadingIcon={<MailIcon />}
          value={emailOrPhone}
          onChange={(e) => setEmailOrPhone(e.target.value)}
          error={fieldErrors.emailOrPhone}
          disabled={isSubmitting}
        />
        <TextField
          tone="soft"
          label="Password"
          type={showPassword ? "text" : "password"}
          autoComplete="current-password"
          placeholder="Enter your password"
          leadingIcon={<LockIcon />}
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
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          error={fieldErrors.password}
          disabled={isSubmitting}
        />

        <div className={styles.rowBetween}>
          <label className={styles.checkboxRow}>
            <input
              type="checkbox"
              checked={keepMeSignedIn}
              onChange={(e) => setKeepMeSignedIn(e.target.checked)}
              disabled={isSubmitting}
            />
            Keep me signed in
          </label>
          <Link to="/forgot-password" className={authFormStyles.link}>
            Forgot password?
          </Link>
        </div>

        <Button type="submit" fullWidth isLoading={isSubmitting} className={authFormStyles.submit}>
          Log in
          <ArrowIcon />
        </Button>
      </form>

      <div className={authFormStyles.divider}>
        <span>New to HunarLink?</span>
      </div>
      <Link to="/register" className={authFormStyles.altBtn}>
        Create an account
      </Link>

      <p className={authFormStyles.secureNote}>
        <ShieldIcon /> Your sign-in is encrypted and protected.
      </p>
    </AuthLayout>
  );
}
