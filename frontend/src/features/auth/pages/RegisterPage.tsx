import { useState, type FormEvent } from "react";
import { Link, useNavigate } from "react-router-dom";
import { AuthLayout } from "../components/AuthLayout";
import { TextField } from "../../../components/ui/TextField";
import { Button } from "../../../components/ui/Button";
import { useAuth } from "../../../context/AuthContext";
import { extractErrorMessage } from "../../../api/httpClient";
import type { RegisterRequest } from "../../../types/auth";
import authFormStyles from "../components/AuthForm.module.css";
import styles from "./RegisterPage.module.css";

type FieldErrors = Partial<Record<keyof RegisterRequest, string>>;

const PHONE_PATTERN = /^03\d{9}$/;

export function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();

  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [role, setRole] = useState<RegisterRequest["role"]>("Requester");

  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  function validate(): boolean {
    const errors: FieldErrors = {};
    if (!fullName.trim()) errors.fullName = "Enter your full name.";
    if (!email.trim()) {
      errors.email = "Enter your email.";
    } else if (!/^\S+@\S+\.\S+$/.test(email)) {
      errors.email = "Enter a valid email address.";
    }
    if (!phone.trim()) {
      errors.phone = "Enter your phone number.";
    } else if (!PHONE_PATTERN.test(phone.trim())) {
      errors.phone = "Use the format 03xxxxxxxxx.";
    }
    if (!password) {
      errors.password = "Enter a password.";
    } else if (password.length < 8) {
      errors.password = "Password must be at least 8 characters.";
    }
    setFieldErrors(errors);
    return Object.keys(errors).length === 0;
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setFormError(null);

    if (!validate()) return;

    setIsSubmitting(true);
    try {
      const result = await register({ fullName: fullName.trim(), email: email.trim(), phone: phone.trim(), password, role });
      navigate("/verify", {
        state: {
          emailOrPhone: result.emailOrPhone,
          maskedPhone: result.maskedPhone,
          otpExpiresAtUtc: result.otpExpiresAtUtc,
          resendCooldownSeconds: result.resendCooldownSeconds,
        },
      });
    } catch (error) {
      setFormError(extractErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AuthLayout
      eyebrow="Step 1 of 2"
      heroHeadline="Create your account"
      heroBody="Takes about a minute. We'll verify your number with a 4-digit code next."
      step={{ current: 1, total: 2 }}
    >
      <h1 className={authFormStyles.title}>Create your account</h1>
      <p className={authFormStyles.subtitle}>Verified by OTP — takes about a minute.</p>

      {formError && (
        <div className={authFormStyles.formError} role="alert">
          {formError}
        </div>
      )}

      <form onSubmit={handleSubmit} noValidate>
        <TextField
          label="Full name"
          type="text"
          autoComplete="name"
          placeholder="Ayesha Khan"
          value={fullName}
          onChange={(e) => setFullName(e.target.value)}
          error={fieldErrors.fullName}
          disabled={isSubmitting}
        />

        <div className={styles.fieldRow}>
          <TextField
            label="Email"
            type="email"
            autoComplete="email"
            placeholder="ayesha@example.com"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            error={fieldErrors.email}
            disabled={isSubmitting}
          />
          <TextField
            label="Phone"
            type="tel"
            autoComplete="tel"
            placeholder="03xx-xxxxxxx"
            value={phone}
            onChange={(e) => setPhone(e.target.value)}
            error={fieldErrors.phone}
            disabled={isSubmitting}
          />
        </div>

        <div className={styles.passwordField}>
          <TextField
            label="Password"
            type={showPassword ? "text" : "password"}
            autoComplete="new-password"
            placeholder="••••••••"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            error={fieldErrors.password}
            disabled={isSubmitting}
          />
          <button
            type="button"
            className={styles.showToggle}
            onClick={() => setShowPassword((v) => !v)}
            tabIndex={-1}
          >
            {showPassword ? "Hide" : "Show"}
          </button>
        </div>

        <div className={styles.roleField}>
          <label className={styles.roleLabel}>Primary role</label>
          <div className={styles.roleRow}>
            <button
              type="button"
              className={role === "Requester" ? styles.roleCardSelected : styles.roleCard}
              onClick={() => setRole("Requester")}
              disabled={isSubmitting}
            >
              <h3>Requester</h3>
              <p>Post jobs, spend credits</p>
            </button>
            <button
              type="button"
              className={role === "Provider" ? styles.roleCardSelected : styles.roleCard}
              onClick={() => setRole("Provider")}
              disabled={isSubmitting}
            >
              <h3>Provider</h3>
              <p>Bid on jobs, earn credits</p>
            </button>
          </div>
        </div>

        <Button type="submit" fullWidth isLoading={isSubmitting}>
          Send verification code
        </Button>
      </form>

      <p className={authFormStyles.footerText}>
        Already registered?{" "}
        <Link to="/login" className={authFormStyles.link}>
          Log in
        </Link>
      </p>
    </AuthLayout>
  );
}
