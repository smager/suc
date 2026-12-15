(function (global) {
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
                    validationErrors || result?.msg || result?.title || `HTTP ${res.status}`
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
            let url = "/client/data/execute";            
            if(endpoint && endpoint=="admin") url = "/admin/data/execute";         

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
            return await this.requestComponents(this.getComponentsUrl(workspace), "GET");
        }

        ,async listComponentResources(workspace) {
            const url = `${this.getComponentsUrl(workspace)}/resources`;
            return await this.requestComponents(url, "GET");
        }

        ,async getComponentResourceForCopy(workspace, resourceId) {
            const url = `${this.getComponentsUrl(workspace)}/resources/${encodeURIComponent(resourceId)}`;
            return await this.requestComponents(url, "GET");
        }

        ,async createComponent(workspace, request) {
            return await this.requestComponents(this.getComponentsUrl(workspace), "POST", request);
        }

        ,async getComponent(workspace, componentId) {
            const url = `${this.getComponentsUrl(workspace)}/${encodeURIComponent(componentId)}`;
            return await this.requestComponents(url, "GET");
        }

        ,async updateComponent(workspace, componentId, request) {
            const url = `${this.getComponentsUrl(workspace)}/${encodeURIComponent(componentId)}`;
            return await this.requestComponents(url, "PUT", request);
        }

        ,async deleteComponent(workspace, componentId, name) {
            const url = `${this.getComponentsUrl(workspace)}/${encodeURIComponent(componentId)}`;
            return await this.requestComponents(url, "DELETE", { name });
        }

        ,async requestComponents(url, method, data) {
            const send = () => fetch(url, {
                method,
                headers: buildHeaders(),
                ...(data === undefined ? {} : { body: JSON.stringify(data) })
            });

            let response = await send();
            if (response.status === 401) {
                await this.refreshComponentAccessToken(url);
                response = await send();
                if (response.status === 401)
                    throw new Error("Your session has expired. Please sign in again.");
            }

            const result = await this.readResponse(response);
            if (!result.ok)
                throw new Error(result.msg || "The component request could not be completed.");
            return result.data;
        }

        ,async refreshComponentAccessToken(url) {
            const refreshToken = localStorage.getItem("refresh_token");
            if (!refreshToken)
                throw new Error("Your session has expired. Please sign in again.");

            const clientInfo = su.getClientConfig();
            if (!clientInfo.apiUrl)
                throw new Error("The API URL is not configured.");

            const endpoint = url.includes("/admin/components")
                ? "/admin/auth/refresh-token"
                : "/client/auth/refresh-token";
            const response = await this.post(
                clientInfo.apiUrl.replace(/\/+$/, "") + endpoint,
                { refreshToken }
            );
            if (!response.ok || !response.data?.accessToken)
                throw new Error("Your session has expired. Please sign in again.");

            localStorage.setItem("access_token", response.data.accessToken);
        }

        ,getComponentsUrl(workspace) {
            const clientInfo = su.getClientConfig();
            if (!clientInfo.apiUrl)
                throw new Error("The API URL is not configured.");

            const endpoint = workspace === "SUC"
                ? "/admin/components"
                : workspace === "SUS"
                    ? "/client/components"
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
                clientInfo.apiUrl + "/client/refresh-token",
                { refreshToken: refreshToken }
            );
            localStorage.setItem("8dsfgjm3450f", refreshToken);
            return refreshToken;
        }

    }
    if (!global) throw new Error("su-core.js is required.");
    global.api = exports;

})(su);