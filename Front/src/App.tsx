import { useState } from 'react';
import SearchBar from './components/SearchBar';
import ResultView from './components/ResultView';
import { UiPlan } from './types';
import './App.css';

function App() {
  const [result, setResult] = useState<UiPlan | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleSearch = async (question: string) => {
    setLoading(true);
    setError(null);
    setResult(null);

    try {
      const apiUrl = import.meta.env.VITE_API_URL || 'http://localhost:8080';
      const response = await fetch(`${apiUrl}/ask`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ question }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.error || 'Erreur lors de la requête');
      }

      const data: UiPlan = await response.json();
      setResult(data);
    } catch (err: any) {
      setError(err.message || 'Une erreur est survenue');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="app">
      <header className="app-header">
        <h1>SearchBar MCP inside React.NET</h1>
        <p className="subtitle">Interrogez AdventureWorks2022 en langage naturel</p>
      </header>

      <main className="app-main">
        <SearchBar onSearch={handleSearch} disabled={loading} />

        {loading && (
          <div className="loading">
            <p>Analyse en cours...</p>
          </div>
        )}

        {error && (
          <div className="error">
            <p>Erreur: {error}</p>
          </div>
        )}

        {result && <ResultView plan={result} />}
      </main>
    </div>
  );
}

export default App;
