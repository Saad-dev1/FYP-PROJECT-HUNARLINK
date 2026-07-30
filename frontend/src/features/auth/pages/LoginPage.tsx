import { useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { TextField } from "../../../components/ui/TextField";
import { Button } from "../../../components/ui/Button";
import { useAuth, dashboardPathForRole } from "../../../context/AuthContext";
import { extractErrorMessage } from "../../../api/httpClient";
import styles from "./LoginPage.module.css";

interface LocationState {
  from?: { pathname: string };
  /** One-off success message shown after e.g. a password reset redirects here. */
  notice?: string;
}

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [emailOrPhone, setEmailOrPhone] = useState("");
  const [password, setPassword] = useState("");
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
    <div className={styles.page}>
      <section className={styles.hero} aria-hidden="true">
        <div className={styles.heroGlow} />
        <div className={styles.heroBrand}>
          <span className={styles.brandMark}>H</span>
          <span className={styles.brandName}>HunarLink</span>
        </div>
        <div className={styles.heroCopy}>
          <h1>
            Good to see
            <br />
            you again.
          </h1>
          <p>Your credits, active jobs, and bids are exactly where you left them.</p>
        </div>
      </section>

      <section className={styles.formPanel}>
        <div className={styles.formInner}>
          <div className={styles.mobileBrand}>
            <span className={styles.brandMarkSmall}>H</span>
          </div>

          <h1 className={styles.title}>Welcome back</h1>
          <p className={styles.subtitle}>Log in to see requests, bids, and your credit balance.</p>

          {notice && (
            <div className={styles.formNotice} role="status">
              {notice}
            </div>
          )}

          {formError && (
            <div className={styles.formError} role="alert">
              {formError}
            </div>
          )}

          <form onSubmit={handleSubmit} noValidate>
            <TextField
              label="Email or phone"
              type="text"
              autoComplete="username"
              placeholder="ayesha@example.com"
              value={emailOrPhone}
              onChange={(e) => setEmailOrPhone(e.target.value)}
              error={fieldErrors.emailOrPhone}
              disabled={isSubmitting}
            />
            <TextField
              label="Password"
              type="password"
              autoComplete="current-password"
              placeholder="••••••••"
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
              <Link to="/forgot-password" className={styles.link}>
                Forgot?
              </Link>
            </div>

            <Button type="submit" fullWidth isLoading={isSubmitting}>
              Log in
            </Button>
          </form>

          <p className={styles.footerText}>
            New here?{" "}
            <Link to="/register" className={styles.link}>
              Create an account
            </Link>
          </p>
        </div>
      </section>
    </div>
  );
}
