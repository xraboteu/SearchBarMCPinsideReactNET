import { useState } from 'react';
import './SearchBar.css';

interface SearchBarProps {
  onSearch: (question: string) => void;
  disabled?: boolean;
}

export default function SearchBar({ onSearch, disabled }: SearchBarProps) {
  const [question, setQuestion] = useState('');

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (question.trim() && !disabled) {
      onSearch(question.trim());
    }
  };

  return (
    <form className="search-bar" onSubmit={handleSubmit}>
      <input
        type="text"
        className="search-input"
        placeholder="Ex: liste moi les 10 produits les plus vendus en 2014"
        value={question}
        onChange={(e) => setQuestion(e.target.value)}
        disabled={disabled}
      />
      <button
        type="submit"
        className="search-button"
        disabled={disabled || !question.trim()}
      >
        {disabled ? 'Recherche...' : 'Rechercher'}
      </button>
    </form>
  );
}
