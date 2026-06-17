import http from 'k6/http';

export const options = {
    vus: 250,
    duration: '60s',
};

const payload = JSON.stringify({
    email : "test@test.com",
    password : "FuckMediatR"
});

const params = {
    headers: {
        'Content-Type': 'application/json',
    },
};

export default function () {
    http.post(
        'https://localhost:5000/mediatr-login',
        payload,
        params
    );
}