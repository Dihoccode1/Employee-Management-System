async function request(path = '', options = {}) {
  const response = await fetch(`/api/payroll${path}`, {
    ...options,
    headers: { Accept: 'application/json', ...(options.body ? { 'Content-Type': 'application/json' } : {}) }
  });
  if (!response.ok) {
    const problem = await response.json().catch(() => null);
    const details = problem?.errors ? Object.values(problem.errors).flat().join(' ') : '';
    throw new Error(details || problem?.title || 'Không thể truy cập bảng lương. Vui lòng thử lại.');
  }
  return response.status === 204 ? null : response.json();
}

export const payroll_api = {
  list: () => request(),
  monthlyAttendance: () => request('/monthly-attendance'),
  preview: values => request('/preview', { method: 'POST', body: JSON.stringify(values) }),
  save: (id, values) => request(id ? `/${id}` : '', {
    method: id ? 'PUT' : 'POST', body: JSON.stringify(values)
  }),
  remove: id => request(`/${id}`, { method: 'DELETE' })
};
