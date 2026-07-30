import { Navigate, Route, Routes } from "react-router-dom";
import { LandingPage } from "../features/landing/pages/LandingPage";
import { LoginPage } from "../features/auth/pages/LoginPage";
import { RegisterPage } from "../features/auth/pages/RegisterPage";
import { OtpVerifyPage } from "../features/auth/pages/OtpVerifyPage";
import { ForgotPasswordPage } from "../features/forgotPassword/pages/ForgotPasswordPage";
import { DashboardPage } from "../features/dashboard/pages/DashboardPage";
import { ExplorePage } from "../features/explore/pages/ExplorePage";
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

      {/* Requester and Provider both land on the same role-aware Dashboard. */}
      <Route
        path="/dashboard"
        element={
          <ProtectedRoute>
            <DashboardPage />
          </ProtectedRoute>
        }
      />
      <Route
        path="/provider/dashboard"
        element={
          <ProtectedRoute>
            <DashboardPage />
          </ProtectedRoute>
        }
      />
      <Route
        path="/explore"
        element={
          <ProtectedRoute>
            <ExplorePage />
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
