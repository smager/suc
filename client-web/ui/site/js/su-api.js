(function (global) {
    const componentActionCodes = {
        SUC: {
            list: "CO-8A55-0F5C",
            resources: "CO-4625-315E",
            copy: "CO-F2FC-F489",
            detail: "CO-92E3-A9EB",
            save: "CO-FA81-9F8D",
            delete: "CO-E8BD-B580"
        },
        SUS: {
            list: "CO-D916-A64A",
            resources: "CO-E80D-893C",
            copy: "CO-DFF9-663D",
            detail: "CO-3D66-8DF2",
            save: "CO-88B4-6F8E",
            delete: "CO-5D1A-B796"
        }
    };

    const buildHeaders = () => {

        const headers = {
            "Content-Type": "application/json"
        };

        const token = localStorage.getItem("access_token");

        if (token) {
            headers.Authorization =
                `Bearer ${token}`;
        }

        return headers;
    };

    const exports = {
        version: "1.0.0"
        ,async readResponse(res) {
            const body = await res.text();
            let result = null;
            if (body) {
                try {
                    result = JSON.parse(body);
                }
                catch (error) {
                    if (!(error instanceof SyntaxError))
                        throw error;
                    if (!res.ok)
                        throw new Error(`HTTP ${res.status}`);
                    throw new Error("The API returned an invalid response.");
                }
            }

            if (!res.ok) {
                const validationErrors = result && result.errors
                    ? Object.values(result.errors).flat().join(" ")
                    : "";
                throw new Error(
                    validationErrors || result?.errMsg || result?.msg || result?.title || `HTTP ${res.status}`
                );
            }

            if (result === null)
                throw new Error("The API returned an empty response.");

            return result;
        }
        ,async post(url, data = {}) {

            const res =
                await fetch(url, {
                    method: "POST",
                    headers: buildHeaders(),
                    body: JSON.stringify(data)
                });

            return await this.readResponse(res);
        },

        async get(url) {

            const res =
                await fetch(url, {
                    headers: buildHeaders()
                });

            return await this.readResponse(res);
        },

        async execute(request,endpoint=null) {
            if (endpoint !== null && endpoint !== "suc" && endpoint !== "sus")
                throw new Error("The developer workspace is not recognized.");
            const url = endpoint === "suc" ? "/suc/data/execute" : "/sus/data/execute";

            var clientInfo = su.getClientConfig();
            return await this.post(
                clientInfo.apiUrl + url,
                request
            );
        }

        ,async sendEmail(request ) {
            var clientInfo = su.getClientConfig();
            return su.api.post( clientInfo.apiUrl + "/email/send",request);
        }

        ,async listComponents(workspace) {
            const result = await this.requestComponentAction(workspace, "list");
            return this.componentRows(result, 0);
        }

        ,async listComponentResources(workspace) {
            const result = await this.requestComponentAction(workspace, "resources");
            return this.componentRows(result, 0);
        }

        ,async getComponentResourceForCopy(workspace, resourceId) {
            const result = await this.requestComponentAction(workspace, "copy", { resourceId });
            const resource = this.componentRows(result, 0)[0];
            if (!resource)
                throw new Error("Shared resource not found.");
            return resource;
        }

        ,async createComponent(workspace, request) {
            return await this.requestComponentAction(workspace, "save", request);
        }

        ,async getComponent(workspace, componentId) {
            const result = await this.requestComponentAction(workspace, "detail", { componentId });
            const component = this.componentRows(result, 0)[0];
            if (!component)
                throw new Error("Component not found.");
            return {
                ...component,
                resources: this.componentRows(result, 1),
                includes: this.componentRows(result, 2)
            };
        }

        ,async updateComponent(workspace, componentId, request) {
            return await this.requestComponentAction(workspace, "save", { ...request, componentId });
        }

        ,async deleteComponent(workspace, componentId, name) {
            return await this.requestComponentAction(workspace, "delete", { componentId, name });
        }

        ,componentRows(result, index) {
            if (!Array.isArray(result) || !Array.isArray(result[index]))
                throw new Error("The component action returned an invalid response.");
            return result[index];
        }

        ,async requestComponentAction(workspace, action, parameters = {}) {
            const url = this.getComponentDataUrl(workspace);
            const actionCode = componentActionCodes[workspace]?.[action];
            if (!actionCode)
                throw new Error("The component action is not configured.");
            const send = () => fetch(url, {
                method: "POST",
                headers: buildHeaders(),
                body: JSON.stringify({ actionCode, parameters })
            });

            let response = await send();
            if (response.status === 401) {
                await this.refreshComponentAccessToken(workspace);
                response = await send();
                if (response.status === 401)
                    throw new Error("Your session has expired. Please sign in again.");
            }

            const result = await this.readResponse(response);
            if (!result.ok)
                throw new Error(result.errMsg || result.msg || "The component request could not be completed.");
            if (result.result === null || result.result === undefined)
                throw new Error("The component action returned an empty response.");
            return result.result;
        }

        ,async refreshComponentAccessToken(workspace) {
            const refreshToken = localStorage.getItem("refresh_token");
            if (!refreshToken)
                throw new Error("Your session has expired. Please sign in again.");

            const clientInfo = su.getClientConfig();
            if (!clientInfo.apiUrl)
                throw new Error("The API URL is not configured.");

            const endpoint = workspace === "SUC" ? "/suc/auth/refresh-token" : "/sus/auth/refresh-token";
            const response = await this.post(
                clientInfo.apiUrl.replace(/\/+$/, "") + endpoint,
                { refreshToken }
            );
            if (!response.ok || !response.data?.accessToken)
                throw new Error("Your session has expired. Please sign in again.");

            localStorage.setItem("access_token", response.data.accessToken);
        }

        ,getComponentDataUrl(workspace) {
            const clientInfo = su.getClientConfig();
            if (!clientInfo.apiUrl)
                throw new Error("The API URL is not configured.");

            const endpoint = workspace === "SUC"
                ? "/suc/data/execute"
                : workspace === "SUS"
                    ? "/sus/data/execute"
                    : null;

            if (!endpoint)
                throw new Error("The developer workspace is not recognized.");

            return clientInfo.apiUrl.replace(/\/+$/, "") + endpoint;
        }

        ,async getNewAccessToken( ) {
            var refreshToken =  localStorage.getItem("8dsfgjm3450f");
            if( refreshToken == null ) location.replace("/login.html");
            var clientInfo = su.getClientConfig();
            refreshToken = await this.post(
                clientInfo.apiUrl + "/sus/auth/refresh-token",
                { refreshToken: refreshToken }
            );
            localStorage.setItem("8dsfgjm3450f", refreshToken);
            return refreshToken;
        }

    }
    if (!global) throw new Error("su-core.js is required.");
    global.api = exports;

})(su);