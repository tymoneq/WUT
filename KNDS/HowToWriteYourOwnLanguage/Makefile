NAME := prezentacja

.PHONY: all pdf clean distclean

# Domyślnie: zbuduj PDF i usuń pliki pośrednie
all: pdf clean

pdf: $(NAME).pdf

$(NAME).pdf: $(NAME).tex $(wildcard Grafiki/*)
	latexmk -pdf -interaction=nonstopmode -halt-on-error $(NAME).tex

# Usuwa pliki pośrednie, zostawia PDF
clean:
	latexmk -c $(NAME).tex
	rm -f $(NAME).nav $(NAME).snm $(NAME).vrb $(NAME).synctex.gz

# Usuwa wszystko, łącznie z PDF
distclean: clean
	latexmk -C $(NAME).tex
