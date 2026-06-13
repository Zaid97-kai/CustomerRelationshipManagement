import axios, { AxiosError } from 'axios';

const client = axios.create({
  baseURL: 'http://localhost:5091/api/',
  headers: { 'Content-Type': 'application/json' },
  timeout: 15_000,
});

// Normalise error messages from the backend's exception middleware
client.interceptors.response.use(
  res => res,
  (err: AxiosError<{ message?: string; Message?: string; errors?: string[] }>) => {
    const data = err.response?.data;
    const message =
      data?.message ??
      data?.Message ??
      (data?.errors?.length ? data.errors.join('; ') : null) ??
      err.message ??
      'Unknown error';
    return Promise.reject(new Error(message));
  },
);

export default client;
