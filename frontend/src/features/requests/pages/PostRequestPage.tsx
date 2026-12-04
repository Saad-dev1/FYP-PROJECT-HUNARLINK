import { useEffect, useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Button } from "../../../components/ui/Button";
import { getRequestFormOptions, createRequest } from "../../../api/requestsApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { RequestFormOptions, ServiceMode } from "../../../types/requests";
import styles from "./PostRequestPage.module.css";

interface FieldErrors {
  categoryId?: string;
  locationId?: string;
  title?: string;
  description?: string;
  creditBudget?: string;
}

export function PostRequestPage() {
  const navigate = useNavigate();

  const [options, setOptions] = useState<RequestFormOptions>({ categories: [], locations: [] });

  const [categoryId, setCategoryId] = useState("");
  const [locationId, setLocationId] = useState("");
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [creditBudget, setCreditBudget] = useState("");
  const [serviceMode, setServiceMode] = useState<ServiceMode>("Physical");

  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Load the category + area dropdowns once.
  useEffect(() => {
    let cancelled = false;
    getRequestFormOptions()
      .then((result) => {
        if (!cancelled) setOptions(result);
      })
      .catch(() => {
        if (!cancelled) setFormError("Couldn't load categories and areas. Refresh to try again.");
      });
    return () => {
      cancelled = true;
    };
  }, []);

  function validate(): FieldErrors {
    const errors: FieldErrors = {};
    if (!categoryId) errors.categoryId = "Choose a category.";
    if (!locationId) errors.locationId = "Choose an area.";
    if (!title.trim()) errors.title = "Give your request a short title.";
    if (!description.trim()) errors.description = "Describe what you need.";

    const budget = Number(creditBudget);
    if (!creditBudget.trim() || Number.isNaN(budget) || budget <= 0) {
      errors.creditBudget = "Set a credit budget greater than zero.";
    }
    return errors;
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setFormError(null);

    const errors = validate();
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setIsSubmitting(true);
    try {
      const created = await createRequest({
        categoryId,
        locationId,
        title: title.trim(),
        description: description.trim(),
        creditBudget: Number(creditBudget),
        serviceMode,
      });
      // Straight to the request's own detail/bids screen — it opens with
      // "no bids yet", the natural next step after publishing.
      navigate(`/requests/${created.id}`);
    } catch (err) {
      setFormError(extractErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <AppShell
      active="Post request"
      title="Post a service request"
      subtitle="Category and area come from predefined lists."
    >
      <div className={styles.grid}>
        <form className={styles.card} onSubmit={handleSubmit} noValidate>
          {formError && (
            <div className={styles.formError} role="alert">
              {formError}
            </div>
          )}

          <div className={styles.row}>
            <div className={styles.field}>
              <label className={styles.label} htmlFor="post-category">
                Category
              </label>
              <select
                id="post-category"
                className={styles.select}
                value={categoryId}
                onChange={(e) => setCategoryId(e.target.value)}
                aria-invalid={Boolean(fieldErrors.categoryId)}
              >
                <option value="">Select a category…</option>
                {options.categories.map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.name}
                  </option>
                ))}
              </select>
              {fieldErrors.categoryId && <p className={styles.errorText}>{fieldErrors.categoryId}</p>}
            </div>

            <div className={styles.field}>
              <label className={styles.label} htmlFor="post-area">
                Area
              </label>
              <select
                id="post-area"
                className={styles.select}
                value={locationId}
                onChange={(e) => setLocationId(e.target.value)}
                aria-invalid={Boolean(fieldErrors.locationId)}
              >
                <option value="">Select an area…</option>
                {options.locations.map((location) => (
                  <option key={location.id} value={location.id}>
                    {location.areaName}
                    {location.city ? `, ${location.city}` : ""}
                  </option>
                ))}
              </select>
              {fieldErrors.locationId && <p className={styles.errorText}>{fieldErrors.locationId}</p>}
            </div>
          </div>

          <div className={styles.field}>
            <label className={styles.label} htmlFor="post-mode">
              Service type
            </label>
            <select
              id="post-mode"
              className={styles.select}
              value={serviceMode}
              onChange={(e) => setServiceMode(e.target.value as ServiceMode)}
            >
              <option value="Physical">Physical: provider comes to your area (plumbing, electrical, repairs)</option>
              <option value="Digital">Digital: done online or remotely (design, tutoring, IT help)</option>
            </select>
            <p className={styles.hintText}>
              {serviceMode === "Physical"
                ? "Providers may include a small visit charge, and you'll get an arrival code to confirm their visit."
                : "No visit needed, so no visit charge or arrival code."}
            </p>
          </div>

          <div className={styles.field}>
            <label className={styles.label} htmlFor="post-title">
              Title
            </label>
            <input
              id="post-title"
              className={styles.input}
              value={title}
              maxLength={150}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="Fix leaking tap — Kitchen"
              aria-invalid={Boolean(fieldErrors.title)}
            />
            {fieldErrors.title && <p className={styles.errorText}>{fieldErrors.title}</p>}
          </div>

          <div className={styles.field}>
            <label className={styles.label} htmlFor="post-description">
              Description
            </label>
            <textarea
              id="post-description"
              className={styles.textarea}
              rows={4}
              value={description}
              maxLength={2000}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Kitchen tap has been dripping for a week. Needs a plumber with their own tools, ideally this weekend."
              aria-invalid={Boolean(fieldErrors.description)}
            />
            {fieldErrors.description && <p className={styles.errorText}>{fieldErrors.description}</p>}
          </div>

          <div className={styles.field}>
            <label className={styles.label} htmlFor="post-budget">
              Credit budget
            </label>
            <div className={styles.budgetWrap}>
              <span className={styles.budgetCoin} aria-hidden="true" />
              <input
                id="post-budget"
                className={styles.budgetInput}
                type="number"
                min={1}
                step={1}
                inputMode="numeric"
                value={creditBudget}
                onChange={(e) => setCreditBudget(e.target.value)}
                placeholder="50"
                aria-invalid={Boolean(fieldErrors.creditBudget)}
              />
            </div>
            {fieldErrors.creditBudget && <p className={styles.errorText}>{fieldErrors.creditBudget}</p>}
          </div>

          <div className={styles.escrowBanner}>
            <span className={styles.escrowIcon} aria-hidden="true">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4">
                <rect x="4" y="10" width="16" height="10" rx="2" />
                <path d="M8 10V7a4 4 0 018 0v3" />
              </svg>
            </span>
            <div>
              <p className={styles.escrowTitle}>Credits are held, not spent yet</p>
              <p className={styles.escrowText}>
                Your balance is only reduced once you assign a bid to a provider.
              </p>
            </div>
          </div>

          <div className={styles.actions}>
            <Button type="submit" isLoading={isSubmitting}>
              Publish request
            </Button>
          </div>
        </form>

        <aside className={styles.tipsCard}>
          <h3 className={styles.tipsTitle}>Tips for good bids</h3>
          <p className={styles.tipsText}>
            Be specific about the problem, mention timing, and set a realistic credit budget. Requests near
            the going rate typically receive bids within a few hours.
          </p>
        </aside>
      </div>
    </AppShell>
  );
}
