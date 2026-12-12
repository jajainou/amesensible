Feature: Home page
	In order to discover ÂmeSensible
	As a visitor
	I want to see what I can do on the home page

Scenario: The home page welcomes the visitor
	Given I open the home page
	Then I see the title "Donner ou recevoir de l'aide près de chez vous"
	And I see the impact of the network

Scenario: The visitor reads the application in another language
	Given I open the home page
	When I choose the language "English"
	Then I see the title "Give or receive help near you"
