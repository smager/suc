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

    const resourceActionCodes = {
        SUC: {
            list: "RE-A165-CA18",
            detail: "RE-43F4-D67C",
            save: "RE-D25D-650B",
            delete: "RE-DBF0-EB5E"
        },
        SUS: {
            list: "RE-A404-F115",
            detail: "RE-3FF4-0F89",
            save: "RE-04BA-5524",
            delete: "RE-B36B-9DCF"
        }
    };

    const appActionCodes = {
        SUC: {
            list: "AP-8B05-EE1A",
            detail: "AP-41CF-8CA1",
            save: "AP-C578-A9D9",
            delete: "AP-088C-F20B"
        },
        SUS: {
            list: "AP-7B51-F0BA",
            detail: "AP-2E93-B5C3"
        }
    };

    const dbConnectionActionCodes = {
        SUC: {
            list: "DB-3521-379F",
            detail: "DB-B4C5-E391",
            save: "DB-D4EF-9FE5",
            delete: "DB-7772-0C0F"
        },
        SUS: {
            list: "DB-B8D4-7661",
            detail: "DB-38BD-449B",
            save: "DB-93A8-2616",
            delete: "DB-E426-E0A4"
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

        ,async listResources(workspace) {
            const result = await this.requestResourceAction(workspace, "list");
            return this.componentRows(result, 0);
        }

        ,async getResource(workspace, resourceId) {
            const result = await this.requestResourceAction(workspace, "detail", { resourceId });
            const resource = this.componentRows(result, 0)[0];
            if (!resource)
                throw new Error("Resource not found.");
            return {
                ...resource,
                components: this.componentRows(result, 1)
            };
        }

        ,async createResource(workspace, request) {
            return await this.requestResourceAction(workspace, "save", request);
        }

        ,async updateResource(workspace, resourceId, request) {
            return await this.requestResourceAction(workspace, "save", { ...request, resourceId });
        }

        ,async deleteResource(workspace, resourceId, name) {
            return await this.requestResourceAction(workspace, "delete", { resourceId, name });
        }

        ,async encryptText(workspace, plainText) {
            const clientInfo = su.getClientConfig();
            if (!clientInfo.apiUrl)
                throw new Error("The API URL is not configured.");
            const url = clientInfo.apiUrl.replace(/\/+$/, "") + "/app/encrypt";
            const send = () => fetch(url, {
                method: "POST",
                headers: buildHeaders(),
                body: JSON.stringify({ body: plainText })
            });

            let response = await send();
            if (response.status === 401) {
                await this.refreshComponentAccessToken(workspace);
                response = await send();
                if (response.status === 401)
                    throw new Error("Your session has expired. Please sign in again.");
            }

            const text = await response.text();
            if (!response.ok)
                throw new Error(text || `Unable to encrypt connection string (HTTP ${response.status}).`);
            if (!text)
                throw new Error("Encryption returned an empty response.");
            try {
                const parsed = JSON.parse(text);
                return typeof parsed === "string" ? parsed : text;
            }
            catch {
                return text;
            }
        }

        ,async listApps(workspace) {
            const result = await this.requestAppAction(workspace, "list");
            return this.componentRows(result, 0);
        }

        ,async getApp(workspace, appId) {
            const result = await this.requestAppAction(workspace, "detail", { appId });
            const app = this.componentRows(result, 0)[0];
            if (!app)
                throw new Error("Application not found.");
            return {
                ...app,
                connections: this.componentRows(result, 1)
            };
        }

        ,async createApp(workspace, request) {
            return await this.requestAppAction(workspace, "save", request);
        }

        ,async updateApp(workspace, appId, request) {
            return await this.requestAppAction(workspace, "save", { ...request, appId });
        }

        ,async deleteApp(workspace, appId, name) {
            return await this.requestAppAction(workspace, "delete", { appId, name });
        }

        ,async listDbConnections(workspace, appId = null) {
            const params = appId ? { appId } : {};
            const result = await this.requestDbConnectionAction(workspace, "list", params);
            return this.componentRows(result, 0);
        }

        ,async getDbConnection(workspace, connectionId) {
            const result = await this.requestDbConnectionAction(workspace, "detail", { connectionId });
            const connection = this.componentRows(result, 0)[0];
            if (!connection)
                throw new Error("Database connection not found.");
            return connection;
        }

        ,async createDbConnection(workspace, request) {
            const payload = { ...request };
            if (payload.plainConnStr) {
                payload.connStr = await this.encryptText(workspace, payload.plainConnStr);
            }
            delete payload.plainConnStr;
            return await this.requestDbConnectionAction(workspace, "save", payload);
        }

        ,async updateDbConnection(workspace, connectionId, request) {
            const payload = { ...request, connectionId };
            if (payload.plainConnStr) {
                payload.connStr = await this.encryptText(workspace, payload.plainConnStr);
            }
            delete payload.plainConnStr;
            return await this.requestDbConnectionAction(workspace, "save", payload);
        }

        ,async deleteDbConnection(workspace, connectionId, name) {
            return await this.requestDbConnectionAction(workspace, "delete", { connectionId, name });
        }

        ,async requestAppAction(workspace, action, parameters = {}) {
            const actionCode = appActionCodes[workspace]?.[action];
            if (!actionCode)
                throw new Error("This application action is not available in your workspace.");
            return await this.requestStudioAction(
                workspace,
                actionCode,
                parameters,
                "The application request could not be completed.",
                "The application action returned an empty response."
            );
        }

        ,async requestDbConnectionAction(workspace, action, parameters = {}) {
            const actionCode = dbConnectionActionCodes[workspace]?.[action];
            if (!actionCode)
                throw new Error("The database connection action is not configured.");
            return await this.requestStudioAction(
                workspace,
                actionCode,
                parameters,
                "The database connection request could not be completed.",
                "The database connection action returned an empty response."
            );
        }

        ,componentRows(result, index) {
            if (!Array.isArray(result) || !Array.isArray(result[index]))
                throw new Error("The action returned an invalid response.");
            return result[index];
        }

        ,async requestResourceAction(workspace, action, parameters = {}) {
            const actionCode = resourceActionCodes[workspace]?.[action];
            if (!actionCode)
                throw new Error("The resource action is not configured.");
            return await this.requestStudioAction(
                workspace,
                actionCode,
                parameters,
                "The resource request could not be completed.",
                "The resource action returned an empty response."
            );
        }

        ,async requestComponentAction(workspace, action, parameters = {}) {
            const actionCode = componentActionCodes[workspace]?.[action];
            if (!actionCode)
                throw new Error("The component action is not configured.");
            return await this.requestStudioAction(
                workspace,
                actionCode,
                parameters,
                "The component request could not be completed.",
                "The component action returned an empty response."
            );
        }

        ,async requestStudioAction(workspace, actionCode, parameters = {}, fallbackError, emptyError) {
            const url = this.getComponentDataUrl(workspace);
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
                throw new Error(result.errMsg || result.msg || fallbackError);
            if (result.result === null || result.result === undefined)
                throw new Error(emptyError);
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