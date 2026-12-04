import { Navigate, Route, Routes } from "react-router-dom";
import { LandingPage } from "../features/landing/pages/LandingPage";
import { LoginPage } from "../features/auth/pages/LoginPage";
import { RegisterPage } from "../features/auth/pages/RegisterPage";
import { OtpVerifyPage } from "../features/auth/pages/OtpVerifyPage";
import { ForgotPasswordPage } from "../features/forgotPassword/pages/ForgotPasswordPage";
import { DashboardPage } from "../features/dashboard/pages/DashboardPage";
import { ExplorePage } from "../features/explore/pages/ExplorePage";
import { PostRequestPage } from "../features/requests/pages/PostRequestPage";
import { RequestBidsPage } from "../features/requests/pages/RequestBidsPage";
import { PlaceBidPage } from "../features/requests/pages/PlaceBidPage";
import { ProviderProfilePage } from "../features/providers/pages/ProviderProfilePage";
import { MyJobsPage } from "../features/jobs/pages/MyJobsPage";
import { ProfilePage } from "../features/profile/pages/ProfilePage";
import { WalletPage } from "../features/wallet/pages/WalletPage";
import { ChatPage } from "../features/chat/pages/ChatPage";
import { RatePage } from "../features/ratings/pages/RatePage";
import { JobTrackingPage } from "../features/jobs/pages/JobTrackingPage";
import { PlaceholderDashboard } from "../pages/PlaceholderDashboard";
import { ProtectedRoute } from "./ProtectedRoute";

export function AppRoutes() {
  return (
    <Routes>
      <Route path="/" element={<LandingPage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />
      <Route path="/verify" element={<OtpVerifyPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />

      {/* Every member (requester and provider in one account) lands on the same Dashboard. */}
      <Route
        path="/dashboard"
        element={
          <ProtectedRoute>
            <DashboardPage />
          </ProtectedRoute>
        }
      />
      {/* Legacy URL from when providers had their own dashboard. */}
      <Route path="/provider/dashboard" element={<Navigate to="/dashboard" replace />} />
      <Route
        path="/explore"
        element={
          <ProtectedRoute>
            <ExplorePage />
          </ProtectedRoute>
        }
      />

      {/* Post Request (FR-3). Declared before the dynamic ":id" route so
          "new" is never mistaken for a request id. */}
      <Route
        path="/requests/new"
        element={
          <ProtectedRoute>
            <PostRequestPage />
          </ProtectedRoute>
        }
      />
      {/* Place Bid (FR-4, provider side). Declared before the bare ":id" route
          for clarity — it's a deeper path, so React Router matches it first
          regardless, but the ordering keeps the bid flow grouped. */}
      <Route
        path="/requests/:id/bid"
        element={
          <ProtectedRoute>
            <PlaceBidPage />
          </ProtectedRoute>
        }
      />
      {/* View Bids / Request detail (FR-4). */}
      <Route
        path="/requests/:id"
        element={
          <ProtectedRoute>
            <RequestBidsPage />
          </ProtectedRoute>
        }
      />

      {/* Provider Profile (FR-2/FR-9) — reached from a bid card's "View profile". */}
      <Route
        path="/providers/:id"
        element={
          <ProtectedRoute>
            <ProviderProfilePage />
          </ProtectedRoute>
        }
      />

      {/* My Jobs (FR-4/FR-6). */}
      <Route
        path="/jobs"
        element={
          <ProtectedRoute>
            <MyJobsPage />
          </ProtectedRoute>
        }
      />

      {/* My Profile & Skills (FR-2): adding a skill is what lets a member offer services. */}
      <Route
        path="/profile"
        element={
          <ProtectedRoute>
            <ProfilePage />
          </ProtectedRoute>
        }
      />

      {/* Messages: requester-provider chat about a request. */}
      <Route
        path="/messages"
        element={
          <ProtectedRoute>
            <ChatPage />
          </ProtectedRoute>
        }
      />
      <Route
        path="/messages/:requestId/:providerId"
        element={
          <ProtectedRoute>
            <ChatPage />
          </ProtectedRoute>
        }
      />

      {/* Credit Wallet (FR-7/FR-8): balance, escrow, history, transfers. */}
      <Route
        path="/wallet"
        element={
          <ProtectedRoute>
            <WalletPage />
          </ProtectedRoute>
        }
      />

      {/* Rate & Review (FR-9): after a job is completed, each party rates the other. */}
      <Route
        path="/jobs/:id/rate"
        element={
          <ProtectedRoute>
            <RatePage />
          </ProtectedRoute>
        }
      />

      {/* Job Tracking (FR-6) — start / mark complete / confirm + credit release. */}
      <Route
        path="/jobs/:id"
        element={
          <ProtectedRoute>
            <JobTrackingPage />
          </ProtectedRoute>
        }
      />

      {/* Admin panel isn't built yet — keep the placeholder so the post-login
          redirect for an Admin account still lands somewhere real. */}
      <Route
        path="/admin"
        element={
          <ProtectedRoute>
            <PlaceholderDashboard roleLabel="Admin" />
          </ProtectedRoute>
        }
      />

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
