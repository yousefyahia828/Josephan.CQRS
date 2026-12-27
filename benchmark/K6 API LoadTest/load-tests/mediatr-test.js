import http from 'k6/http';
import { check, fail, sleep } from 'k6';

export const options = {
    vus: 250,
    duration: '60s',
};

// Local run by default. Compose passes the address of the API container.
const baseUrl = __ENV.BASE_URL || 'https://localhost:5000';

const payload = JSON.stringify({
    email: "test@test.com",
    password: "FuckMediatR"
});

const params = {
    headers: {
        'Content-Type': 'application/json',
    },
};

export function setup() {
    // Waits for the API and creates the user. It fails harmlessly when the user already exists.
    for (let attempt = 0; attempt < 30; attempt++) {
        if (http.post(`${baseUrl}/register`, payload, params).status !== 0) break;
        sleep(1);
    }

    const status = http.post(`${baseUrl}/mediatr-login`, payload, params).status;
    if (status !== 200) fail(`Login returned ${status}, not 200.`);
}

export default function () {
    const response = http.post(`${baseUrl}/mediatr-login`, payload, params);
    check(response, { 'status is 200': (r) => r.status === 200 });
}
