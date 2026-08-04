import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { ProviderProfile } from "../types/providerProfile";

/** Loads a provider's reputation, skills and reviews for the Provider Profile screen (FR-2/FR-9). */
export async function getProviderProfile(providerId: string): Promise<ProviderProfile> {
  const response = await httpClient.get<ApiResponse<ProviderProfile>>(`/providers/${providerId}`);
  return response.data.data as ProviderProfile;
}
