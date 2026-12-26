import type { IntegrationKind, IntegrationStatus, IntegrationTestDraft } from "@/models/Settings/IntegrationStatus";
import { axiosInstance } from "../utils/axiosInstance";

const domain = "settings/integrations";

export const getIntegrationStatusesCall = (): Promise<IntegrationStatus[]> => {
	return axiosInstance.get<IntegrationStatus[]>(`${domain}/status`).then((response) => {
		return response.data;
	});
};

export const testIntegrationCall = (
	integration: IntegrationKind,
	draft: IntegrationTestDraft,
): Promise<IntegrationStatus> => {
	return axiosInstance.post<IntegrationStatus>(`${domain}/${integration}/test`, draft).then((response) => {
		return response.data;
	});
};
