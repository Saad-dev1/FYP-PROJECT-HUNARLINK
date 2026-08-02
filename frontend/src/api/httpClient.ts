import axios, { AxiosError } from "axios";
import type { ApiResponse } from "../types/auth";
import { getStoredToken } from "../utils/tokenStorage";

export const httpClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5115/api",
  headers: {
    "Content-Type": "application/json",
        "ngrok-skip-browser-warning": "true",
  },
});

httpClient.interceptors.request.use((config) => {
  const token = getStoredToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

/**
 * Every backend error response is an ApiResponse<T> with success: false.
 * This normalizes network failures and validation failures into one
 * human-readable string so pages don't need to know the difference.
 */
export function extractErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const axiosError = error as AxiosError<ApiResponse<unknown>>;

    if (!axiosError.response) {
      return "Can't reach the server. Check your connection and try again.";
    }

    const body = axiosError.response.data;
    if (body?.errors?.length) {
      return body.errors[0];
    }
    if (body?.message) {
      return body.message;
    }
  }

  return "Something went wrong. Please try again.";
}
