import React, { useEffect, useState } from 'react';
import apiClient from '../../api/apiClient';

interface StudentResult {
  courseCode: string;
  courseName: string;
  creditHours: number;
  week7Score?: number;
  week12Score?: number;
  prefinalScore?: number;
  finalScore?: number;
  totalScore?: number;
  letterGrade?: string;
}

export const StudentResults: React.FC = () => {
  const [results, setResults] = useState<StudentResult[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    apiClient.get<StudentResult[]>('/students/me/results')
      .then((res) => {
        setResults(res.data);
      })
      .catch((err) => {
        console.error(err);
        setError('Failed to retrieve academic results.');
      })
      .finally(() => {
        setLoading(false);
      });
  }, []);

  if (loading) {
    return <div className="brand-subtitle">Loading academic results...</div>;
  }

  if (error) {
    return <div style={{ color: 'var(--error)' }}>{error}</div>;
  }

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '24px' }}>
      <div className="glass-panel" style={{ padding: '32px' }}>
        <h1 style={{ marginBottom: '8px' }}>Academic Results</h1>
        <p style={{ color: 'var(--text-muted)' }}>Official grading sheets and continuous assessment scores.</p>
      </div>

      <div className="glass-panel" style={{ overflowX: 'auto', padding: '24px' }}>
        {results.length === 0 ? (
          <p style={{ color: 'var(--text-muted)', textAlign: 'center' }}>No results published or enrolled sections found.</p>
        ) : (
          <table style={{ width: '100%', borderCollapse: 'collapse', textAlign: 'left' }}>
            <thead>
              <tr style={{ borderBottom: '1px solid var(--border-color)', color: 'var(--text-muted)', fontSize: '0.9rem' }}>
                <th style={{ padding: '16px 12px' }}>Course</th>
                <th style={{ padding: '16px 12px' }}>Credits</th>
                <th style={{ padding: '16px 12px' }}>Week 7</th>
                <th style={{ padding: '16px 12px' }}>Week 12</th>
                <th style={{ padding: '16px 12px' }}>Prefinal</th>
                <th style={{ padding: '16px 12px' }}>Final</th>
                <th style={{ padding: '16px 12px' }}>Total</th>
                <th style={{ padding: '16px 12px' }}>Grade</th>
              </tr>
            </thead>
            <tbody>
              {results.map((r, i) => (
                <tr key={i} style={{ borderBottom: '1px solid rgba(255,255,255,0.05)', transition: 'var(--transition)' }}>
                  <td style={{ padding: '16px 12px' }}>
                    <div style={{ fontWeight: 'bold' }}>{r.courseCode}</div>
                    <div style={{ fontSize: '0.85rem', color: 'var(--text-muted)' }}>{r.courseName}</div>
                  </td>
                  <td style={{ padding: '16px 12px' }}>{r.creditHours}</td>
                  <td style={{ padding: '16px 12px' }}>{r.week7Score !== undefined ? r.week7Score : '-'}</td>
                  <td style={{ padding: '16px 12px' }}>{r.week12Score !== undefined ? r.week12Score : '-'}</td>
                  <td style={{ padding: '16px 12px' }}>{r.prefinalScore !== undefined ? r.prefinalScore : '-'}</td>
                  <td style={{ padding: '16px 12px' }}>{r.finalScore !== undefined ? r.finalScore : '-'}</td>
                  <td style={{ padding: '16px 12px', fontWeight: 'bold', color: 'var(--accent)' }}>
                    {r.totalScore !== undefined ? r.totalScore : '-'}
                  </td>
                  <td style={{ padding: '16px 12px' }}>
                    {r.letterGrade ? (
                      <span style={{
                        padding: '4px 8px',
                        background: r.letterGrade.startsWith('F') ? 'rgba(239, 68, 68, 0.2)' : 'rgba(16, 185, 129, 0.2)',
                        border: r.letterGrade.startsWith('F') ? '1px solid var(--error)' : '1px solid var(--success)',
                        color: r.letterGrade.startsWith('F') ? 'var(--error)' : 'var(--success)',
                        borderRadius: '4px',
                        fontSize: '0.85rem',
                        fontWeight: 'bold'
                      }}>
                        {r.letterGrade}
                      </span>
                    ) : (
                      <span style={{ color: 'var(--text-muted)', fontSize: '0.85rem' }}>Pending</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
};
