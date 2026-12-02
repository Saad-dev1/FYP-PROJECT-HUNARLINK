import { forwardRef, useId, type InputHTMLAttributes, type ReactNode } from "react";
import styles from "./TextField.module.css";

interface TextFieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string;
  error?: string;
  /** Optional icon drawn inside the field, before the text. */
  leadingIcon?: ReactNode;
  /** Optional control drawn inside the field, after the text (e.g. a show/hide toggle). */
  trailing?: ReactNode;
  /** "soft" = the tinted field used on the auth screens. Defaults to the plain white field. */
  tone?: "default" | "soft";
}

export const TextField = forwardRef<HTMLInputElement, TextFieldProps>(
  ({ label, error, id, leadingIcon, trailing, tone = "default", ...inputProps }, ref) => {
    const generatedId = useId();
    const fieldId = id ?? generatedId;
    const errorId = `${fieldId}-error`;

    return (
      <div className={styles.field}>
        <label htmlFor={fieldId}>{label}</label>
        <div className={styles.wrap} data-tone={tone} data-invalid={Boolean(error)}>
          {leadingIcon && <span className={styles.lead}>{leadingIcon}</span>}
          <input
            ref={ref}
            id={fieldId}
            className={leadingIcon ? `${styles.input} ${styles.withLead}` : styles.input}
            aria-invalid={Boolean(error)}
            aria-describedby={error ? errorId : undefined}
            {...inputProps}
          />
          {trailing}
        </div>
        {error && (
          <p id={errorId} className={styles.errorText} role="alert">
            {error}
          </p>
        )}
      </div>
    );
  }
);

TextField.displayName = "TextField";
