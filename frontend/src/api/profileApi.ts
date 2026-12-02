import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { MyProfile, SaveSkillInput, UpdateProfileInput } from "../types/profile";

/** Loads the member's own account details, skills and dropdown options (FR-2). */
export async function getMyProfile(): Promise<MyProfile> {
  const response = await httpClient.get<ApiResponse<MyProfile>>("/me/profile");
  return response.data.data as MyProfile;
}

/** Saves the editable account details (name, default area). */
export async function updateMyProfile(input: UpdateProfileInput): Promise<MyProfile> {
  const response = await httpClient.put<ApiResponse<MyProfile>>("/me/profile", input);
  return response.data.data as MyProfile;
}

/** Lists a new skill. Having at least one skill is what lets the member place bids. */
export async function addSkill(input: SaveSkillInput): Promise<MyProfile> {
  const response = await httpClient.post<ApiResponse<MyProfile>>("/me/skills", input);
  return response.data.data as MyProfile;
}

/** Edits one of the member's own skills. */
export async function updateSkill(skillId: string, input: SaveSkillInput): Promise<MyProfile> {
  const response = await httpClient.put<ApiResponse<MyProfile>>(`/me/skills/${skillId}`, input);
  return response.data.data as MyProfile;
}

/** Removes one of the member's own skills. */
export async function removeSkill(skillId: string): Promise<MyProfile> {
  const response = await httpClient.delete<ApiResponse<MyProfile>>(`/me/skills/${skillId}`);
  return response.data.data as MyProfile;
}

/** The member's current credit balance, for the credit chip in the top bar. */
export async function getCreditBalance(): Promise<number> {
  const response = await httpClient.get<ApiResponse<number>>("/me/balance");
  return response.data.data as number;
}
