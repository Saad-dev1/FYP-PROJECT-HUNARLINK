import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Button } from "../../../components/ui/Button";
import { Chip } from "../../../components/ui/Chip";
import {
  IconArrowRight,
  IconCalendar,
  IconCrown,
  IconInbox,
  IconMail,
  IconMapPin,
  IconPen,
  IconPhone,
  IconStar,
  IconTrophy,
  IconBriefcase,
  IconVerified,
} from "../../../components/layout/icons";
import { addSkill, getMyProfile, removeSkill, updateMyProfile, updateSkill } from "../../../api/profileApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { MyProfile } from "../../../types/profile";
import styles from "./ProfilePage.module.css";

const BIO_MAX = 500;

function initials(name: string): string {
  return name
    .split(" ")
    .map((part) => part[0])
    .filter(Boolean)
    .slice(0, 2)
    .join("")
    .toUpperCase();
}

function monthYear(isoUtc: string): string {
  return new Date(isoUtc).toLocaleDateString(undefined, { month: "short", year: "numeric" });
}

function Stars({ score }: { score: number }) {
  return (
    <span className={styles.stars} aria-label={`${score} out of 5 stars`}>
      {Array.from({ length: 5 }).map((_, i) => (
        <IconStar key={i} width={13} height={13} className={i < score ? styles.starFilled : styles.starEmpty} />
      ))}
    </span>
  );
}

export function ProfilePage() {
  const [profile, setProfile] = useState<MyProfile | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  // ---- edit profile (name, area, about) ----
  const [editingProfile, setEditingProfile] = useState(false);
  const [fullName, setFullName] = useState("");
  const [areaId, setAreaId] = useState("");
  const [bio, setBio] = useState("");
  const [isSavingProfile, setIsSavingProfile] = useState(false);

  // ---- manage skills ----
  const [managingSkills, setManagingSkills] = useState(false);
  const [skillFormOpen, setSkillFormOpen] = useState(false);
  const [editingSkillId, setEditingSkillId] = useState<string | null>(null);
  const [skillCategoryId, setSkillCategoryId] = useState("");
  const [skillDescription, setSkillDescription] = useState("");
  const [isSavingSkill, setIsSavingSkill] = useState(false);
  const [removingSkillId, setRemovingSkillId] = useState<string | null>(null);

  const [message, setMessage] = useState<{ tone: "success" | "error"; text: string } | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    setLoadError(null);
    try {
      setProfile(await getMyProfile());
    } catch (err) {
      setLoadError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  // ---------- profile editing ----------

  function startEditProfile() {
    if (!profile) return;
    setFullName(profile.fullName);
    setAreaId(profile.defaultLocationId ?? "");
    setBio(profile.bio ?? "");
    setMessage(null);
    setEditingProfile(true);
  }

  async function handleSaveProfile(event: FormEvent) {
    event.preventDefault();
    setIsSavingProfile(true);
    setMessage(null);
    try {
      setProfile(
        await updateMyProfile({ fullName: fullName.trim(), defaultLocationId: areaId || null, bio: bio.trim() || null }),
      );
      setEditingProfile(false);
      setMessage({ tone: "success", text: "Profile updated." });
    } catch (err) {
      setMessage({ tone: "error", text: extractErrorMessage(err) });
    } finally {
      setIsSavingProfile(false);
    }
  }

  // ---------- skill editing ----------

  function openAddSkill() {
    setEditingSkillId(null);
    setSkillCategoryId(profile?.categories[0]?.id ?? "");
    setSkillDescription("");
    setSkillFormOpen(true);
    setMessage(null);
  }

  function openEditSkill(skillId: string) {
    const skill = profile?.skills.find((s) => s.id === skillId);
    if (!skill) return;
    setEditingSkillId(skill.id);
    setSkillCategoryId(skill.categoryId);
    setSkillDescription(skill.description);
    setSkillFormOpen(true);
    setMessage(null);
  }

  function closeSkillForm() {
    setSkillFormOpen(false);
    setEditingSkillId(null);
  }

  function finishManagingSkills() {
    closeSkillForm();
    setManagingSkills(false);
  }

  async function handleSaveSkill(event: FormEvent) {
    event.preventDefault();
    setIsSavingSkill(true);
    setMessage(null);
    const input = { categoryId: skillCategoryId, description: skillDescription.trim() };
    try {
      setProfile(editingSkillId ? await updateSkill(editingSkillId, input) : await addSkill(input));
      setMessage({ tone: "success", text: editingSkillId ? "Skill updated." : "Skill added. You can now bid on requests." });
      closeSkillForm();
    } catch (err) {
      setMessage({ tone: "error", text: extractErrorMessage(err) });
    } finally {
      setIsSavingSkill(false);
    }
  }

  async function handleRemoveSkill(skillId: string) {
    setRemovingSkillId(skillId);
    setMessage(null);
    try {
      setProfile(await removeSkill(skillId));
      setMessage({ tone: "success", text: "Skill removed." });
      if (editingSkillId === skillId) closeSkillForm();
    } catch (err) {
      setMessage({ tone: "error", text: extractErrorMessage(err) });
    } finally {
      setRemovingSkillId(null);
    }
  }

  return (
    <AppShell active="Profile" title="My profile" subtitle="How you appear to everyone on HunarLink.">
      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} aria-hidden="true" />}

      {!isLoading && loadError && (
        <div className={styles.errorState} role="alert">
          <p>{loadError}</p>
          <button type="button" className={styles.retryButton} onClick={() => void load()}>
            Try again
          </button>
        </div>
      )}

      {!isLoading && !loadError && profile && (
        <div className={styles.page}>
          {message && (
            <div className={message.tone === "success" ? styles.successBanner : styles.errorBanner} role="status">
              {message.text}
            </div>
          )}

          {/* ================= hero ================= */}
          <section className={styles.hero}>
            <div className={styles.heroGlow} aria-hidden="true" />
            <span className={styles.avatar}>{initials(profile.fullName)}</span>

            <div className={styles.heroMain}>
              <h2 className={styles.name}>
                {profile.fullName}
                <IconVerified width={22} height={22} className={styles.verified} aria-label="Verified account" />
              </h2>
              <div className={styles.chipRow}>
                <span className={styles.roleChip}>
                  <IconCrown width={13} height={13} />
                  {profile.isProvider ? "Requester & provider" : "Member"}
                </span>
                {profile.defaultArea && (
                  <span className={styles.glassChip}>
                    <IconMapPin width={13} height={13} />
                    {profile.defaultArea}
                  </span>
                )}
                <span className={styles.glassChip}>
                  <IconCalendar width={13} height={13} />
                  Member since {monthYear(profile.memberSinceUtc)}
                </span>
              </div>
              <p className={styles.contact}>
                <span className={styles.contactItem}>
                  <IconMail width={14} height={14} />
                  {profile.email}
                </span>
                {profile.phone && (
                  <span className={styles.contactItem}>
                    <IconPhone width={14} height={14} />
                    {profile.phone}
                  </span>
                )}
              </p>
            </div>

            <div className={styles.heroActions}>
              {!editingProfile && (
                <button type="button" className={styles.heroEdit} onClick={startEditProfile}>
                  <IconPen width={15} height={15} />
                  Edit profile
                </button>
              )}
              {profile.isProvider && (
                <Link to={`/providers/${profile.id}`} className={styles.publicLink}>
                  View public profile
                  <IconArrowRight width={14} height={14} />
                </Link>
              )}
            </div>
          </section>

          {/* ================= edit form ================= */}
          {editingProfile && (
            <section className={styles.card}>
              <h3 className={styles.sectionTitle}>Edit profile</h3>
              <form onSubmit={handleSaveProfile} className={styles.editForm}>
                <label className={styles.field}>
                  <span className={styles.label}>Full name</span>
                  <input
                    className={styles.input}
                    value={fullName}
                    onChange={(e) => setFullName(e.target.value)}
                    maxLength={150}
                    required
                    disabled={isSavingProfile}
                    autoFocus
                  />
                </label>

                <div className={styles.fieldRow}>
                  <label className={styles.field}>
                    <span className={styles.label}>Default area</span>
                    <select
                      className={styles.input}
                      value={areaId}
                      onChange={(e) => setAreaId(e.target.value)}
                      disabled={isSavingProfile}
                    >
                      <option value="">No default</option>
                      {profile.locations.map((location) => (
                        <option key={location.id} value={location.id}>
                          {location.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  <div className={styles.field}>
                    <span className={styles.label}>Email &amp; phone</span>
                    <div className={styles.readonlyBox}>
                      {profile.email}
                      {profile.phone ? ` · ${profile.phone}` : ""}
                    </div>
                  </div>
                </div>

                <label className={styles.field}>
                  <span className={styles.label}>About you</span>
                  <textarea
                    className={styles.input}
                    value={bio}
                    onChange={(e) => setBio(e.target.value)}
                    maxLength={BIO_MAX}
                    rows={4}
                    placeholder="What you do, what you're good at, when you're available…"
                    disabled={isSavingProfile}
                  />
                  <span className={styles.counter}>
                    {bio.length}/{BIO_MAX}
                  </span>
                </label>

                <div className={styles.formActions}>
                  <Button type="submit" isLoading={isSavingProfile}>
                    Save changes
                  </Button>
                  <button
                    type="button"
                    className={styles.textButton}
                    onClick={() => setEditingProfile(false)}
                    disabled={isSavingProfile}
                  >
                    Cancel
                  </button>
                </div>
              </form>
            </section>
          )}

          {/* ================= stats ================= */}
          <section className={styles.stats} aria-label="Your stats">
            <div className={styles.statTile}>
              <span className={`${styles.statIcon} ${styles.toneIndigo}`}>
                <IconStar width={20} height={20} />
              </span>
              <div className={styles.statText}>
                <span className={styles.statLabel}>Rating</span>
                <span className={styles.statValue}>{profile.rating !== null ? profile.rating.toFixed(1) : "—"}</span>
                <span className={styles.statHint}>
                  {profile.ratingCount === 0
                    ? "No reviews yet"
                    : `${profile.ratingCount} ${profile.ratingCount === 1 ? "review" : "reviews"}`}
                </span>
              </div>
            </div>
            <div className={styles.statTile}>
              <span className={`${styles.statIcon} ${styles.toneGreen}`}>
                <IconBriefcase width={20} height={20} />
              </span>
              <div className={styles.statText}>
                <span className={styles.statLabel}>Jobs completed</span>
                <span className={styles.statValue}>{profile.completedJobs}</span>
                <span className={styles.statHint}>as a provider</span>
              </div>
            </div>
            <div className={styles.statTile}>
              <span className={`${styles.statIcon} ${styles.toneBlue}`}>
                <IconInbox width={20} height={20} />
              </span>
              <div className={styles.statText}>
                <span className={styles.statLabel}>Requests posted</span>
                <span className={styles.statValue}>{profile.postedRequests}</span>
                <span className={styles.statHint}>as a requester</span>
              </div>
            </div>
            <div className={styles.statTile}>
              <span className={`${styles.statIcon} ${styles.toneGold}`}>
                <IconTrophy width={20} height={20} />
              </span>
              <div className={styles.statText}>
                <span className={styles.statLabel}>Skills</span>
                <span className={styles.statValue}>{profile.skills.length}</span>
                <span className={styles.statHint}>{profile.isProvider ? "can bid on requests" : "add one to start bidding"}</span>
              </div>
            </div>
          </section>

          <div className={styles.columns}>
            <div className={styles.mainCol}>
              {/* ================= about ================= */}
              <section className={styles.card}>
                <h3 className={styles.sectionTitle}>About</h3>
                {profile.bio ? (
                  <p className={styles.bio}>{profile.bio}</p>
                ) : (
                  <p className={styles.emptyInline}>
                    You haven't written a description yet.{" "}
                    <button type="button" className={styles.inlineLink} onClick={startEditProfile}>
                      Add one
                    </button>{" "}
                    so people know who they're working with.
                  </p>
                )}
              </section>

              {/* ================= skills ================= */}
              <section className={styles.card}>
                <div className={styles.cardHeader}>
                  <div>
                    <h3 className={styles.sectionTitle}>Skills</h3>
                    <p className={styles.hint}>
                      {profile.isProvider
                        ? "Requesters can find you, and you can bid on requests in these categories."
                        : "List what you can offer to start bidding on other people's requests."}
                    </p>
                  </div>
                  {!managingSkills ? (
                    <Button variant="secondary" type="button" onClick={() => setManagingSkills(true)}>
                      {profile.skills.length === 0 ? "+ Add skills" : "Edit skills"}
                    </Button>
                  ) : (
                    <Button variant="secondary" type="button" onClick={finishManagingSkills}>
                      Done
                    </Button>
                  )}
                </div>

                {managingSkills && !skillFormOpen && (
                  <button type="button" className={styles.addSkillButton} onClick={openAddSkill}>
                    + Add a skill
                  </button>
                )}

                {managingSkills && skillFormOpen && (
                  <form onSubmit={handleSaveSkill} className={styles.skillForm}>
                    <label className={styles.field}>
                      <span className={styles.label}>Category</span>
                      <select
                        className={styles.input}
                        value={skillCategoryId}
                        onChange={(e) => setSkillCategoryId(e.target.value)}
                        disabled={isSavingSkill}
                        required
                      >
                        {profile.categories.map((category) => (
                          <option key={category.id} value={category.id}>
                            {category.name}
                          </option>
                        ))}
                      </select>
                    </label>
                    <label className={styles.field}>
                      <span className={styles.label}>What you offer</span>
                      <input
                        className={styles.input}
                        value={skillDescription}
                        onChange={(e) => setSkillDescription(e.target.value)}
                        placeholder="e.g. Plumbing, or O-level maths, weekends"
                        maxLength={500}
                        required
                        disabled={isSavingSkill}
                      />
                    </label>
                    <div className={styles.formActions}>
                      <Button type="submit" isLoading={isSavingSkill}>
                        {editingSkillId ? "Save skill" : "Add skill"}
                      </Button>
                      <button type="button" className={styles.textButton} onClick={closeSkillForm} disabled={isSavingSkill}>
                        Cancel
                      </button>
                    </div>
                  </form>
                )}

                {profile.skills.length === 0 ? (
                  !managingSkills && <p className={styles.emptyInline}>No skills listed yet.</p>
                ) : (
                  <ul className={styles.skillList}>
                    {profile.skills.map((skill) => (
                      <li key={skill.id} className={styles.skillRow}>
                        <div className={styles.skillInfo}>
                          <Chip as="span">{skill.category}</Chip>
                          <span className={styles.skillText}>{skill.description}</span>
                        </div>
                        {managingSkills && (
                          <div className={styles.skillActions}>
                            <button type="button" className={styles.textButton} onClick={() => openEditSkill(skill.id)}>
                              Edit
                            </button>
                            <button
                              type="button"
                              className={styles.dangerButton}
                              onClick={() => void handleRemoveSkill(skill.id)}
                              disabled={removingSkillId === skill.id}
                            >
                              {removingSkillId === skill.id ? "Removing…" : "Remove"}
                            </button>
                          </div>
                        )}
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </div>

            {/* ================= reviews ================= */}
            <aside className={styles.sideCol}>
              <section className={styles.card}>
                <h3 className={styles.sectionTitle}>Reviews</h3>
                {profile.reviews.length === 0 ? (
                  <p className={styles.emptyInline}>No reviews yet. They'll show up here after you complete jobs.</p>
                ) : (
                  <ul className={styles.reviewList}>
                    {profile.reviews.map((review) => (
                      <li key={review.id} className={styles.review}>
                        <div className={styles.reviewTop}>
                          <span className={styles.reviewAvatar}>{initials(review.raterName)}</span>
                          <div>
                            <p className={styles.reviewer}>{review.raterName}</p>
                            <Stars score={review.score} />
                          </div>
                          <span className={styles.reviewDate}>{monthYear(review.createdAtUtc)}</span>
                        </div>
                        {review.comment && <p className={styles.reviewText}>{review.comment}</p>}
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </aside>
          </div>
        </div>
      )}
    </AppShell>
  );
}
